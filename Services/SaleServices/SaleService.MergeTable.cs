using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
		/// <summary>
		/// Gộp nhiều bàn nguồn vào một bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD03)
		/// </summary>
	public partial class SaleService
	{
		
		public async Task<MergeTableDTO?> MergeTablesAsync(
			List<string> fromTableIds,
			string toTableId,
			string? username = null,
			Dictionary<string, byte[]>? fromRowVersions = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim/Distinct
			if (fromTableIds == null || fromTableIds.Count == 0 || string.IsNullOrWhiteSpace(toTableId))
			{
				throw new ArgumentException("Vui lòng chọn đầy đủ bàn nguồn và bàn đích.");
			}

			toTableId = toTableId.Trim();

			foreach (var fromTableId in fromTableIds)
			{
				if (string.IsNullOrWhiteSpace(fromTableId))
				{
					throw new ArgumentException("Mã bàn nguồn không hợp lệ. Vui lòng chọn đầy đủ bàn nguồn.");
				}

				if (string.Equals(fromTableId.Trim(), toTableId, StringComparison.OrdinalIgnoreCase))
				{
					throw new InvalidOperationException("Bàn nguồn và bàn đích không được trùng nhau.");
				}
			}

			// Chuẩn hóa và lọc trùng mã bàn nguồn (không phân biệt chữ hoa/thường)
			fromTableIds = fromTableIds
				.Select(id => id.Trim())
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList();

			// 2. Lấy danh sách bàn nguồn và bàn đích từ DB (kèm đơn chưa thanh toán và lịch đặt bàn)
			var fromTables = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.Where(b => fromTableIds.Contains(b.MaBan))
				.ToListAsync(cancellationToken);

			var toTable = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == toTableId, cancellationToken);

			if (fromTables.Count != fromTableIds.Count)
			{
				throw new KeyNotFoundException("Không tìm thấy một hoặc nhiều bàn nguồn.");
			}

			if (toTable == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn đích.");
			}

			// 3. Check RowVersion cho từng bàn nguồn và bàn đích
			if (fromRowVersions != null && fromRowVersions.Count > 0)
			{
				foreach (var table in fromTables)
				{
					if (fromRowVersions.TryGetValue(table.MaBan, out var expectedRv)
						&& expectedRv is { Length: > 0 }
						&& !table.RowVersion.SequenceEqual(expectedRv))
					{
						var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;
						throw new DbUpdateConcurrencyException($"Trạng thái {tableName} vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
					}
				}
			}

			if (toRowVersion is { Length: > 0 } && !toTable.RowVersion.SequenceEqual(toRowVersion))
			{
				throw new DbUpdateConcurrencyException("Trạng thái bàn đích vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái nghiệp vụ gộp bàn
			foreach (var table in fromTables)
			{
				if (table.TrangThaiBan != TableEnum.Occupied && table.TrangThaiBan != TableEnum.InUse)
				{
					var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;
					throw new InvalidOperationException($"{tableName} không ở trạng thái có khách hoặc đang dùng nên không thể gộp.");
				}
			}

			if (toTable.TrangThaiBan != TableEnum.Occupied
				&& toTable.TrangThaiBan != TableEnum.InUse
				&& toTable.TrangThaiBan != TableEnum.Available)
			{
				throw new InvalidOperationException("Bàn đích phải là bàn đang có khách, đang dùng hoặc bàn trống.");
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			var movedOrders = fromTables
				.SelectMany(t => t.DonHangs)
				.ToList();

			var allMergedOrders = toTable.DonHangs
				.Concat(movedOrders)
				.ToList();

			// 6. Thực hiện gộp bàn trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				// Chuyển toàn bộ đơn hàng chưa thanh toán của các bàn nguồn sang bàn đích
				foreach (var order in movedOrders)
				{
					order.MaBan = toTable.MaBan;
				}

				// Cập nhật trạng thái bàn đích
				var hasInUseOrOrderedItems = allMergedOrders.Any(dh => dh.ChiTietDonHangs.Any())
					|| toTable.TrangThaiBan == TableEnum.InUse
					|| fromTables.Any(t => t.TrangThaiBan == TableEnum.InUse);
				toTable.TrangThaiBan = hasInUseOrOrderedItems ? TableEnum.InUse : TableEnum.Occupied;

				if (toRowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(toTable, toRowVersion);
				}

				// Lấy mã hành động gộp bàn từ DB (tự thêm nếu chưa có)
				var mergeActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.MergeTable,
					cancellationToken);

				// Trả trạng thái cho từng bàn nguồn và ghi lịch sử gộp bàn
				var now = DateTime.Now;
				foreach (var table in fromTables)
				{
					table.TrangThaiBan = table.ThongTinDatBans.Any()
						? TableEnum.Reserved
						: TableEnum.Available;

					if (fromRowVersions != null
						&& fromRowVersions.TryGetValue(table.MaBan, out var expectedRv)
						&& expectedRv is { Length: > 0 })
					{
						_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(table, expectedRv);
					}

					await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
					{
						MaHanhDong = mergeActionCode,
						MaBanCu = table.MaBan,
						MaBanMoi = toTable.MaBan,
						MaNhanVien = employeeId,
						ThoiGian = now
					}, cancellationToken);
				}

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

			return new MergeTableDTO
			{
				FromListTable = fromTables
					.Select(t => (TableDTO?)MapToTableDTO(t, Array.Empty<DonHang>()))
					.ToList(),
				ToTable = MapToTableDTO(toTable, allMergedOrders),
				EmployeeId = employeeId?.ToString()
			};
		}
	}
}
