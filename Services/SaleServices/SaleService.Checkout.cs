using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
	/// Thanh toán hóa đơn của bàn (hỗ trợ kiểm soát đồng thời RowVersion, ghi NganSach/ChiTietThuTien và lịch sử HD07)
	/// </summary>
	public partial class SaleService
	{
		public async Task<CheckoutDTO?> CheckoutAsync(
			string tableId,
			decimal customerPaid,
			bool setTableAvailable = false,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim
			if (string.IsNullOrWhiteSpace(tableId))
			{
				throw new ArgumentException("Vui lòng chọn bàn cần thanh toán.");
			}

			tableId = tableId.Trim();

			if (customerPaid < 0)
			{
				throw new ArgumentException("Số tiền khách đưa không được nhỏ hơn 0.");
			}

			// 2. Lấy thông tin bàn từ DB (kèm lịch đặt bàn và đơn chưa thanh toán)
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn cần thanh toán.");
			}

			var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;

			// 3. Kiểm tra RowVersion sớm để chống xung đột đồng thời
			if (rowVersion is { Length: > 0 } && !table.RowVersion.SequenceEqual(rowVersion))
			{
				throw new DbUpdateConcurrencyException($"Trạng thái {tableName} vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái bàn, đơn chưa thanh toán và số tiền khách đưa
			if (table.TrangThaiBan != TableEnum.Occupied && table.TrangThaiBan != TableEnum.InUse)
			{
				throw new InvalidOperationException("Chỉ có thể thanh toán bàn đang có khách hoặc đang sử dụng.");
			}

			var unpaidOrders = table.DonHangs
				.OrderBy(dh => dh.NgayTao)
				.ThenBy(dh => dh.MaDonHang, StringComparer.OrdinalIgnoreCase)
				.ToList();

			var paidItemsSnapshot = MapToTableDTO(table, unpaidOrders).OrderedItems;
			if (!unpaidOrders.Any() || !paidItemsSnapshot.Any())
			{
				throw new InvalidOperationException($"{tableName} hiện chưa có món nào chưa thanh toán.");
			}

			var totalAmount = unpaidOrders
				.SelectMany(dh => dh.ChiTietDonHangs)
				.Sum(ct => ct.SoLuong * ct.DonGia);

			if (customerPaid < totalAmount)
			{
				throw new ArgumentException($"Số tiền khách đưa ({customerPaid:N0} đ) nhỏ hơn tổng tiền cần thanh toán ({totalAmount:N0} đ).");
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var paidAt = DateTime.Now;
			var paidOrderIds = unpaidOrders.Select(dh => dh.MaDonHang).ToList();

			// 6. Thực hiện thanh toán trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// Lấy hoặc tạo mã hành động thu tiền trong HanhDongThuChi để tránh lỗi FK trên NganSach
				var revenueActions = await _unitOfWork.GenericRepository<HanhDongThuChi>()
					.Query()
					.AsNoTracking()
					.ToListAsync(cancellationToken);

				var revenueAction = revenueActions.FirstOrDefault(hd =>
					string.Equals(hd.TenHanhDong?.Trim(), "Thu bán hàng", StringComparison.OrdinalIgnoreCase)
					|| (hd.MaThu.HasValue && !hd.MaChi.HasValue));

				int revenueActionId;
				if (revenueAction != null)
				{
					revenueActionId = revenueAction.MaHanhDong;
				}
				else
				{
					revenueActionId = revenueActions.Any()
						? revenueActions.Max(hd => hd.MaHanhDong) + 1
						: 1;

					await _unitOfWork.GenericRepository<HanhDongThuChi>().AddAsync(new HanhDongThuChi
					{
						MaHanhDong = revenueActionId,
						TenHanhDong = "Thu bán hàng",
						MoTa = "Thanh toán hóa đơn"
					}, cancellationToken);
				}

				var budgetDescription = $"Thanh toán {tableName} ({string.Join(", ", paidOrderIds)})";
				if (budgetDescription.Length > 150)
				{
					budgetDescription = budgetDescription[..150];
				}

				var budgetEntry = new NganSach
				{
					Ngay = DateOnly.FromDateTime(paidAt),
					Loai = "Thu",
					KhoanMuc = budgetDescription,
					MaHanhDongThuChi = revenueActionId
				};
				await _unitOfWork.GenericRepository<NganSach>().AddAsync(budgetEntry, cancellationToken);

				// Chuyển toàn bộ đơn chưa thanh toán sang Đã thanh toán và ghi ChiTietThuTien
				foreach (var order in unpaidOrders)
				{
					var orderTotal = order.ChiTietDonHangs.Sum(ct => ct.SoLuong * ct.DonGia);
					order.TongTien = orderTotal;
					order.TrangThai = OrderEnum.Paid;

					await _unitOfWork.GenericRepository<ChiTietThuTien>().AddAsync(new ChiTietThuTien
					{
						MaDonHang = order.MaDonHang,
						MaGiaoDichNavigation = budgetEntry,
						SoTienThu = orderTotal,
						NgayThu = paidAt
					}, cancellationToken);
				}

				// Đổi trạng thái bàn theo tùy chọn của thu ngân
				if (setTableAvailable)
				{
					table.TrangThaiBan = table.ThongTinDatBans.Any()
						? TableEnum.Reserved
						: TableEnum.Available;
				}
				else
				{
					table.TrangThaiBan = TableEnum.Occupied;
				}

				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(table, nameof(Ban.TrangThaiBan));

				if (rowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(table, rowVersion);
				}

				// Ghi lịch sử thao tác bàn
				var checkoutActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.Checkout,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = checkoutActionCode,
					MaBanCu = table.MaBan,
					MaBanMoi = null,
					MaNhanVien = employeeId,
					ThoiGian = paidAt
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

			return new CheckoutDTO
			{
				Table = MapToTableDTO(table, Array.Empty<DonHang>()),
				PaidOrderIds = paidOrderIds,
				PaidItems = paidItemsSnapshot,
				TotalAmount = totalAmount,
				CustomerPaid = customerPaid,
				ChangeAmount = customerPaid - totalAmount,
				SetTableAvailable = setTableAvailable,
				PaidAt = paidAt,
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
