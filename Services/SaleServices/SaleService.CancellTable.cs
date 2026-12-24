using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
		/// <summary>
		/// Hủy bàn và toàn bộ đơn chưa thanh toán của bàn (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD05)
		/// </summary>
	public partial class SaleService
	{
		
		public async Task<CancelTableDTO?> CancelTableAsync(
			string tableId,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim
			if (string.IsNullOrWhiteSpace(tableId))
			{
				throw new ArgumentException("Vui lòng chọn bàn cần hủy.");
			}

			tableId = tableId.Trim();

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
				throw new KeyNotFoundException("Không tìm thấy bàn cần hủy.");
			}

			// 3. Kiểm tra RowVersion sớm để chống xung đột đồng thời
			if (rowVersion is { Length: > 0 } && !table.RowVersion.SequenceEqual(rowVersion))
			{
				var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;
				throw new DbUpdateConcurrencyException($"Trạng thái {tableName} vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái nghiệp vụ hủy bàn
			if (table.TrangThaiBan != TableEnum.Occupied && table.TrangThaiBan != TableEnum.InUse)
			{
				throw new InvalidOperationException("Chỉ có thể hủy bàn đang có khách hoặc đang sử dụng.");
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var unpaidOrders = table.DonHangs.ToList();

			// 6. Thực hiện hủy bàn trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// Chuyển toàn bộ đơn hàng chưa thanh toán của bàn sang trạng thái Đã hủy (OrderEnum.Cancelled)
				foreach (var order in unpaidOrders)
				{
					order.TrangThai = OrderEnum.Cancelled;
				}

				// Trả trạng thái bàn về Đã đặt (nếu có lịch đặt bàn) hoặc Trống
				table.TrangThaiBan = table.ThongTinDatBans.Any()
					? TableEnum.Reserved
					: TableEnum.Available;

				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(table, nameof(Ban.TrangThaiBan));

				if (rowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(table, rowVersion);
				}

				// Lấy mã hành động hủy bàn từ DB (tự thêm nếu chưa có) và ghi lịch sử
				var cancelActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.CancelTable,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = cancelActionCode,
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

			var cancelledItems = MapToTableDTO(table, unpaidOrders).OrderedItems;

			return new CancelTableDTO
			{
				Table = MapToTableDTO(table, Array.Empty<DonHang>()),
				CancelledItems = cancelledItems,
				CancelledOrderCount = unpaidOrders.Count,
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
