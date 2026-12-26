using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
		/// Chuyển bàn từ bàn nguồn sang bàn đích (đang trống), có kiểm soát đồng thời bằng RowVersion
		/// </summary>
	public partial class SaleService
	{
		
		public async Task<TransferTableDTO?> TransferTableAsync(
			string fromTableId,
			string toTableId,
			string? username = null,
			byte[]? fromRowVersion = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(fromTableId) || string.IsNullOrWhiteSpace(toTableId))
			{
				throw new ArgumentException("Vui lòng chọn đầy đủ bàn nguồn và bàn đích.");
			}

			if (string.Equals(fromTableId, toTableId, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException("Bàn nguồn và bàn đích không được trùng nhau.");
			}

			var fromTable = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == fromTableId, cancellationToken);

			if (fromTable == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn nguồn.");
			}

			var toTable = await _unitOfWork.GenericRepository<Ban>()

				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
				.FirstOrDefaultAsync(b => b.MaBan == toTableId, cancellationToken);

			if (toTable == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn đích.");
			}

			// Kiểm tra RowVersion nếu client gửi kèm để chống xung đột cập nhật đồng thời
			if (fromRowVersion != null && fromRowVersion.Length > 0 && !fromTable.RowVersion.SequenceEqual(fromRowVersion))
			{
				throw new DbUpdateConcurrencyException("Trạng thái bàn nguồn vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			if (toRowVersion != null && toRowVersion.Length > 0 && !toTable.RowVersion.SequenceEqual(toRowVersion))
			{
				throw new DbUpdateConcurrencyException("Trạng thái bàn đích vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			if (fromTable.TrangThaiBan != TableEnum.Occupied && fromTable.TrangThaiBan != TableEnum.InUse)
			{
				throw new InvalidOperationException("Chỉ có thể chuyển từ bàn đang có khách hoặc đang sử dụng.");
			}

			if (toTable.TrangThaiBan != TableEnum.Available)
			{
				throw new InvalidOperationException("Bàn đích phải là bàn trống.");
			}

			if (toTable.DonHangs.Any())
			{
				throw new InvalidOperationException("Bàn đích hiện vẫn còn đơn hàng chưa thanh toán.");
			}

			// Ghi log user thao tác
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var movedOrders = fromTable.DonHangs.ToList();

			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// 1. Chuyển toàn bộ đơn hàng chưa thanh toán sang bàn đích
				foreach (var order in movedOrders)
				{
					order.MaBan = toTable.MaBan;
				}

				// 2. Cập nhật trạng thái bàn đích và bàn nguồn (kèm OriginalValue cho RowVersion nếu có)
				toTable.TrangThaiBan = fromTable.TrangThaiBan;
				fromTable.TrangThaiBan = fromTable.ThongTinDatBans.Any()
					? TableEnum.Reserved
					: TableEnum.Available;

				if (fromRowVersion != null && fromRowVersion.Length > 0)
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(fromTable, fromRowVersion);
				}

				if (toRowVersion != null && toRowVersion.Length > 0)
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(toTable, toRowVersion);
				}

				// 3. Lấy mã hành động chuyển bàn từ DB (tự thêm nếu chưa có) và ghi lịch sử
				var transferActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.TransferTable,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = transferActionCode,
					MaBanCu = fromTable.MaBan,
					MaBanMoi = toTable.MaBan,
					MaNhanVien = employeeId,
					ThoiGian = DateTime.Now
				}, cancellationToken);

				await _unitOfWork.CommitTransactionAsync(cancellationToken);
			}



			//Double sumission, race condition, concurrency control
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

			return new TransferTableDTO
			{
				FromTable = MapToTableDTO(fromTable, Array.Empty<DonHang>()),
				ToTable = MapToTableDTO(toTable, movedOrders),
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
