using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
	/// Order món tại bàn (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD06)
	/// </summary>
	public partial class SaleService
	{
		public async Task<OrderMenuDTO?> OrderMenuAsync(
			string tableId,
			Dictionary<string, int> itemsToOrder,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim
			if (string.IsNullOrWhiteSpace(tableId))
			{
				throw new ArgumentException("Vui lòng chọn bàn cần gọi món.");
			}

			tableId = tableId.Trim();

			if (itemsToOrder == null || itemsToOrder.Count == 0)
			{
				throw new ArgumentException("Vui lòng chọn ít nhất một món để gọi.");
			}

			// Chuẩn hóa danh sách món cần gọi (chặn số âm, bỏ qua món số lượng 0, gộp trùng mã món)
			var normalizedItems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			foreach (var item in itemsToOrder)
			{
				if (string.IsNullOrWhiteSpace(item.Key))
				{
					throw new ArgumentException("Mã món gọi không hợp lệ.");
				}

				if (item.Value < 0)
				{
					throw new ArgumentException("Số lượng món gọi không được nhỏ hơn 0.");
				}

				if (item.Value == 0)
				{
					continue;
				}

				var dishId = item.Key.Trim();
				normalizedItems[dishId] = normalizedItems.TryGetValue(dishId, out var existingQty)
					? existingQty + item.Value
					: item.Value;
			}

			if (normalizedItems.Count == 0)
			{
				throw new ArgumentException("Vui lòng chọn ít nhất một món có số lượng lớn hơn 0.");
			}

			// 2. Lấy thông tin bàn từ DB (kèm đơn chưa thanh toán và lịch đặt bàn)
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn cần gọi món.");
			}

			// 3. Kiểm tra RowVersion sớm để chống xung đột đồng thời
			if (rowVersion is { Length: > 0 } && !table.RowVersion.SequenceEqual(rowVersion))
			{
				var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;
				throw new DbUpdateConcurrencyException($"Trạng thái {tableName} vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái bàn và sự tồn tại của các món trong thực đơn
			if (table.TrangThaiBan == TableEnum.Cleaning || table.TrangThaiBan == TableEnum.Maintenance)
			{
				throw new InvalidOperationException("Bàn đang dọn hoặc bảo trì nên không thể gọi món.");
			}

			var requestedDishIds = normalizedItems.Keys.ToList();
			var dishesFromDb = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.Where(td => requestedDishIds.Contains(td.MaMon))
				.ToListAsync(cancellationToken);

			var dishLookup = dishesFromDb.ToDictionary(td => td.MaMon, StringComparer.OrdinalIgnoreCase);
			foreach (var dishId in requestedDishIds)
			{
				if (!dishLookup.ContainsKey(dishId))
				{
					throw new KeyNotFoundException($"Món '{dishId}' không tồn tại trong thực đơn.");
				}
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử và gán vào đơn mới
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var orderedItemsResult = new List<OrderedItemDTO>();
			DonHang targetOrder;

			// 6. Thực hiện gọi món trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// Lấy đơn chưa thanh toán hiện có của bàn, hoặc tạo đơn mới nếu bàn chưa có đơn
				targetOrder = table.DonHangs
					.OrderByDescending(dh => dh.NgayTao)
					.ThenByDescending(dh => dh.MaDonHang, StringComparer.OrdinalIgnoreCase)
					.FirstOrDefault()!;

				if (targetOrder == null)
				{
					var newOrderId = await GenerateNextOrderIdAsync(cancellationToken);
					targetOrder = new DonHang
					{
						MaDonHang = newOrderId,
						NgayTao = DateTime.Now,
						MaBan = table.MaBan,
						MaNhanVien = employeeId,
						TrangThai = OrderEnum.Unpaid,
						TongTien = 0m
					};

					await _unitOfWork.GenericRepository<DonHang>().AddAsync(targetOrder, cancellationToken);
					table.DonHangs.Add(targetOrder);
				}

				// Cộng dồn số lượng nếu đơn đã có món cùng MaMon, ngược lại thêm ChiTietDonHang mới
				foreach (var (dishId, orderQty) in normalizedItems)
				{
					var dish = dishLookup[dishId];
					var existingDetail = targetOrder.ChiTietDonHangs
						.FirstOrDefault(ct => string.Equals(ct.MaMon, dish.MaMon, StringComparison.OrdinalIgnoreCase));

					decimal appliedUnitPrice;
					if (existingDetail != null)
					{
						existingDetail.SoLuong += orderQty;
						appliedUnitPrice = existingDetail.DonGia;
					}
					else
					{
						appliedUnitPrice = dish.GiaTien;
						targetOrder.ChiTietDonHangs.Add(new ChiTietDonHang
						{
							MaDonHang = targetOrder.MaDonHang,
							MaMon = dish.MaMon,
							SoLuong = orderQty,
							DonGia = dish.GiaTien,
							MaMonNavigation = dish
						});
					}

					orderedItemsResult.Add(new OrderedItemDTO
					{
						DishId = dish.MaMon,
						DishName = string.IsNullOrWhiteSpace(dish.TenMon) ? dish.MaMon : dish.TenMon,
						Quantity = orderQty,
						UnitPrice = appliedUnitPrice
					});
				}

				// Cập nhật tổng tiền đơn hàng
				targetOrder.TongTien = targetOrder.ChiTietDonHangs.Sum(ct => ct.SoLuong * ct.DonGia);

				// Cập nhật trạng thái bàn sang Đang dùng và kích hoạt kiểm tra RowVersion
				table.TrangThaiBan = TableEnum.InUse;
				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(table, nameof(Ban.TrangThaiBan));

				if (rowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(table, rowVersion);
				}

				// Lấy mã hành động gọi món từ DB (tự thêm nếu chưa có) và ghi lịch sử
				var orderActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.OrderMenu,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = orderActionCode,
					MaBanCu = table.MaBan,
					MaBanMoi = null,
					MaNhanVien = employeeId,
					ThoiGian = DateTime.Now
				}, cancellationToken);

				await _unitOfWork.CommitTransactionAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw new DbUpdateConcurrencyException("Trạng thái bàn vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}
			catch
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw;
			}

			return new OrderMenuDTO
			{
				Table = MapToTableDTO(table, table.DonHangs),
				OrderId = targetOrder.MaDonHang,
				OrderedItems = orderedItemsResult,
				AddedAmount = orderedItemsResult.Sum(x => x.Quantity * x.UnitPrice),
				TotalOrderAmount = targetOrder.TongTien ?? 0m,
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
