using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
		/// <summary>
		/// Tách món ăn từ bàn nguồn sang bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD04)
		/// </summary>
	public partial class SaleService
	{

		
		public async Task<SplitTableDTO?> SplitTableAsync(
			string fromTableId,
			string toTableId,
			Dictionary<string, int> itemsToSplit,
			string? username = null,
			byte[]? fromRowVersion = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim
			if (string.IsNullOrWhiteSpace(fromTableId) || string.IsNullOrWhiteSpace(toTableId))
			{
				throw new ArgumentException("Vui lòng chọn đầy đủ bàn nguồn và bàn đích.");
			}

			fromTableId = fromTableId.Trim();
			toTableId = toTableId.Trim();

			if (string.Equals(fromTableId, toTableId, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException("Bàn nguồn và bàn đích không được trùng nhau.");
			}

			if (itemsToSplit == null || itemsToSplit.Count == 0)
			{
				throw new ArgumentException("Vui lòng chọn ít nhất một món cần tách.");
			}

			// Chuẩn hóa danh sách món cần tách (chặn số âm, bỏ qua món số lượng 0, gộp trùng mã món)
			var normalizedItems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			foreach (var item in itemsToSplit)
			{
				if (string.IsNullOrWhiteSpace(item.Key))
				{
					throw new ArgumentException("Mã món cần tách không hợp lệ.");
				}

				if (item.Value < 0)
				{
					throw new ArgumentException("Số lượng món cần tách không được nhỏ hơn 0.");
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
				throw new ArgumentException("Vui lòng chọn ít nhất một món có số lượng lớn hơn 0 để tách.");
			}

			// 2. Lấy thông tin bàn nguồn và bàn đích từ DB (chỉ lấy đơn chưa thanh toán)
			var fromTable = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietThuTiens)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.ApDungKhuyenMais)
				.FirstOrDefaultAsync(b => b.MaBan == fromTableId, cancellationToken);

			var toTable = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == toTableId, cancellationToken);

			if (fromTable == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn nguồn.");
			}

			if (toTable == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn đích.");
			}

			// 3. Kiểm tra RowVersion sớm để chống xung đột đồng thời
			if (fromRowVersion is { Length: > 0 } && !fromTable.RowVersion.SequenceEqual(fromRowVersion))
			{
				throw new DbUpdateConcurrencyException("Trạng thái bàn nguồn vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			if (toRowVersion is { Length: > 0 } && !toTable.RowVersion.SequenceEqual(toRowVersion))
			{
				throw new DbUpdateConcurrencyException("Trạng thái bàn đích vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái bàn và số lượng món cần tách
			if (fromTable.TrangThaiBan != TableEnum.Occupied && fromTable.TrangThaiBan != TableEnum.InUse)
			{
				throw new InvalidOperationException("Chỉ có thể tách từ bàn đang có khách hoặc đang sử dụng.");
			}

			if (toTable.TrangThaiBan != TableEnum.Available
				&& toTable.TrangThaiBan != TableEnum.Occupied
				&& toTable.TrangThaiBan != TableEnum.InUse)
			{
				throw new InvalidOperationException("Bàn đích phải là bàn trống, đang có khách hoặc đang sử dụng.");
			}

			if (itemsToSplit == null || !itemsToSplit.Any())
			{
				throw new ArgumentException("Danh sách món cần tách không hợp lệ.");
			}

			var sourceOrders = fromTable.DonHangs
				.OrderBy(dh => dh.NgayTao)
				.ThenBy(dh => dh.MaDonHang, StringComparer.OrdinalIgnoreCase)
				.ToList();

			var allSourceDetails = sourceOrders
				.SelectMany(dh => dh.ChiTietDonHangs)
				.ToList();

			if (!allSourceDetails.Any())
			{
				throw new InvalidOperationException("Bàn nguồn hiện chưa có món nào để tách.");
			}

			foreach (var (dishId, splitQty) in normalizedItems)
			{
				var matchingDetails = allSourceDetails
					.Where(ct => string.Equals(ct.MaMon, dishId, StringComparison.OrdinalIgnoreCase))
					.ToList();

				if (!matchingDetails.Any())
				{
					throw new KeyNotFoundException($"Món '{dishId}' không có trong đơn chưa thanh toán của bàn nguồn.");
				}

				var availableQty = matchingDetails.Sum(ct => ct.SoLuong);
				if (splitQty > availableQty)
				{
					var dishName = matchingDetails.First().MaMonNavigation?.TenMon ?? dishId;
					throw new InvalidOperationException($"Số lượng tách của món '{dishName}' ({splitQty}) vượt quá số lượng hiện có trên bàn nguồn ({availableQty}).");
				}
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var splitItemsResult = new List<OrderedItemDTO>();

			// 6. Thực hiện tách món trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// Lấy đơn chưa thanh toán hiện có của bàn đích, hoặc tạo đơn mới nếu bàn đích chưa có đơn
				var targetOrder = toTable.DonHangs
					.OrderByDescending(dh => dh.NgayTao)
					.ThenByDescending(dh => dh.MaDonHang, StringComparer.OrdinalIgnoreCase)
					.FirstOrDefault();

				if (targetOrder == null)
				{
					var newOrderId = await GenerateNextOrderIdAsync(cancellationToken);
					targetOrder = new DonHang
					{
						MaDonHang = newOrderId,
						NgayTao = DateTime.Now,
						MaBan = toTable.MaBan,
						MaNhanVien = employeeId,
						TrangThai = OrderEnum.Unpaid,
						TongTien = 0m
					};

					await _unitOfWork.GenericRepository<DonHang>().AddAsync(targetOrder, cancellationToken);
					toTable.DonHangs.Add(targetOrder);
				}

				// Trừ số lượng món ở bàn nguồn và cộng sang đơn đích
				foreach (var (dishId, splitQty) in normalizedItems)
				{
					var remainingToSplit = splitQty;
					string canonicalDishId = dishId;
					string dishName = dishId;
					decimal unitPrice = 0m;
					ThucDon? dishNav = null;

					foreach (var sourceOrder in sourceOrders)
					{
						if (remainingToSplit <= 0)
						{
							break;
						}

						var sourceDetail = sourceOrder.ChiTietDonHangs
							.FirstOrDefault(ct => string.Equals(ct.MaMon, dishId, StringComparison.OrdinalIgnoreCase));

						if (sourceDetail == null)
						{
							continue;
						}

						canonicalDishId = sourceDetail.MaMon;
						dishNav ??= sourceDetail.MaMonNavigation;
						dishName = sourceDetail.MaMonNavigation?.TenMon ?? sourceDetail.MaMon;
						unitPrice = sourceDetail.DonGia;

						if (sourceDetail.SoLuong > remainingToSplit)
						{
							sourceDetail.SoLuong -= remainingToSplit;
							remainingToSplit = 0;
						}
						else
						{
							remainingToSplit -= sourceDetail.SoLuong;

							if (sourceDetail.ApDungKhuyenMais.Any())
							{
								_unitOfWork.GenericRepository<ApDungKhuyenMai>()
									.DeleteRange(sourceDetail.ApDungKhuyenMais.ToList());
							}

							sourceOrder.ChiTietDonHangs.Remove(sourceDetail);
							_unitOfWork.GenericRepository<ChiTietDonHang>().Delete(sourceDetail);
						}
					}

					// Cộng dồn vào đơn đích nếu đã có món cùng MaMon, ngược lại thêm mới
					var existingTargetDetail = targetOrder.ChiTietDonHangs
						.FirstOrDefault(ct => string.Equals(ct.MaMon, canonicalDishId, StringComparison.OrdinalIgnoreCase));

					if (existingTargetDetail != null)
					{
						existingTargetDetail.SoLuong += splitQty;
					}
					else
					{
						targetOrder.ChiTietDonHangs.Add(new ChiTietDonHang
						{
							MaDonHang = targetOrder.MaDonHang,
							MaMon = canonicalDishId,
							SoLuong = splitQty,
							DonGia = unitPrice,
							MaMonNavigation = dishNav!
						});
					}

					splitItemsResult.Add(new OrderedItemDTO
					{
						DishId = canonicalDishId,
						DishName = dishName,
						Quantity = splitQty,
						UnitPrice = unitPrice
					});
				}

				// Cập nhật lại tổng tiền và dọn các đơn nguồn đã bị tách hết món
				foreach (var sourceOrder in sourceOrders)
				{
					if (!sourceOrder.ChiTietDonHangs.Any() && !sourceOrder.ChiTietThuTiens.Any())
					{
						fromTable.DonHangs.Remove(sourceOrder);
						_unitOfWork.GenericRepository<DonHang>().Delete(sourceOrder);
					}
					else
					{
						sourceOrder.TongTien = sourceOrder.ChiTietDonHangs.Sum(ct => ct.SoLuong * ct.DonGia);
					}
				}

				targetOrder.TongTien = targetOrder.ChiTietDonHangs.Sum(ct => ct.SoLuong * ct.DonGia);

				// Cập nhật trạng thái 2 bàn
				var fromStillHasItems = fromTable.DonHangs.Any(dh => dh.ChiTietDonHangs.Any());
				fromTable.TrangThaiBan = fromStillHasItems
					? TableEnum.InUse
					: (fromTable.ThongTinDatBans.Any() ? TableEnum.Reserved : TableEnum.Available);
				toTable.TrangThaiBan = TableEnum.InUse;

				// Đánh dấu TrangThaiBan thay đổi để EF Core luôn chạy UPDATE Ban (kiểm tra & tăng RowVersion kể cả khi InUse -> InUse)
				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(fromTable, nameof(Ban.TrangThaiBan));
				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(toTable, nameof(Ban.TrangThaiBan));

				if (fromRowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(fromTable, fromRowVersion);
				}

				if (toRowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(toTable, toRowVersion);
				}

				// Lấy mã hành động tách bàn từ DB (tự thêm nếu chưa có) và ghi lịch sử
				var splitActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.SplitTable,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = splitActionCode,
					MaBanCu = fromTable.MaBan,
					MaBanMoi = toTable.MaBan,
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

			return new SplitTableDTO
			{
				FromTable = MapToTableDTO(fromTable, fromTable.DonHangs),
				ToTable = MapToTableDTO(toTable, toTable.DonHangs),
				SplitItems = splitItemsResult,
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
