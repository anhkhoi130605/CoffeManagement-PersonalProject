using CoffeManagement.DTOs.Sale;
using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CoffeManagement.Services
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.5 Quản lý bán hàng (UC04).
	/// Chức năng: Quản lý bàn (xem, chuyển, gộp, tách, hủy, đặt bàn), gọi món, thanh toán hóa đơn và cài đặt in ấn (Ban, DonHang, ChiTietDonHang, ThongTinDatBan, LichSuThaoTacBan, CaiDatInAn).
	/// </summary>
	public class SalesService : ISalesService
	{
		private readonly IUnitOfWork _unitOfWork;

		public SalesService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}




		/// <summary>
		/// Xem tất cả các bàn
		/// </summary>
		public async Task<List<TableDTO>> GetAllTablesAsync(CancellationToken cancellationToken = default)
		{
			var tables = await _unitOfWork.GenericRepository<Ban>().GetAllAsync(cancellationToken);

			return tables
				.OrderBy(t => t.MaBan.Length)
				.ThenBy(t => t.MaBan, StringComparer.OrdinalIgnoreCase)
				.Select(t => new TableDTO
				{
					Id = t.MaBan,
					Name = string.IsNullOrWhiteSpace(t.TenBan) ? t.MaBan : t.TenBan,
					Status = t.TrangThaiBan,
					RowVersion = t.RowVersion
				})
				.ToList();
		}

		/// <summary>
		/// Lấy chi tiết bàn theo ID (món đã gọi + thông tin đặt trước)
		/// </summary>
		public async Task<TableDTO?> GetTableByIdAsync(string tableId, CancellationToken cancellationToken = default)
		{
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				return null;
			}

			return MapToTableDTO(table, table.DonHangs);
		}








		/// <summary>
		/// Chuyển bàn từ bàn nguồn sang bàn đích (đang trống), có kiểm soát đồng thời bằng RowVersion
		/// </summary>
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





		/// <summary>
		/// Gộp nhiều bàn nguồn vào một bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD03)
		/// </summary>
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






		/// <summary>
		/// Tách món ăn từ bàn nguồn sang bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD04)
		/// </summary>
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

		/// <summary>
		/// Sinh mã đơn hàng mới theo định dạng DHxxxx (ví dụ: DH0011)
		/// </summary>
		private async Task<string> GenerateNextOrderIdAsync(CancellationToken cancellationToken)
		{
			var existingIds = await _unitOfWork.GenericRepository<DonHang>()
				.Query()
				.AsNoTracking()
				.Where(dh => dh.MaDonHang.StartsWith("DH"))
				.Select(dh => dh.MaDonHang)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			foreach (var id in existingIds)
			{
				if (id.Length > 2 && int.TryParse(id.Substring(2), out var number) && number > maxNumber)
				{
					maxNumber = number;
				}
			}

			return $"DH{maxNumber + 1:D4}";
		}
		





		/// <summary>
		/// Hủy bàn và toàn bộ đơn chưa thanh toán của bàn (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD05)
		/// </summary>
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






		/// <summary>
		/// Đặt trước bàn cho khách hàng (hỗ trợ kiểm soát đồng thời RowVersion và ghi lịch sử HD01)
		/// </summary>
		public async Task<ReserveTableDTO?> ReserveTableAsync(
			ReservationDTO request,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào trước khi Trim
			if (request == null)
			{
				throw new ArgumentException("Vui lòng nhập đầy đủ thông tin đặt bàn.");
			}

			if (string.IsNullOrWhiteSpace(request.TableId))
			{
				throw new ArgumentException("Vui lòng chọn bàn cần đặt.");
			}

			if (string.IsNullOrWhiteSpace(request.CustomerName))
			{
				throw new ArgumentException("Vui lòng nhập tên khách hàng.");
			}

			if (string.IsNullOrWhiteSpace(request.PhoneNumber))
			{
				throw new ArgumentException("Vui lòng nhập số điện thoại khách hàng.");
			}

			var tableId = request.TableId.Trim();
			var customerName = request.CustomerName.Trim();
			var phoneNumber = request.PhoneNumber.Trim();

			if (customerName.Length > 20)
			{
				throw new ArgumentException("Tên khách hàng không được vượt quá 20 ký tự.");
			}

			if (!Regex.IsMatch(phoneNumber, @"^0\d{9}$"))
			{
				throw new ArgumentException("Số điện thoại phải bắt đầu bằng số 0 và gồm đúng 10 chữ số.");
			}

			if (request.Date == default)
			{
				throw new ArgumentException("Vui lòng chọn ngày đặt bàn hợp lệ.");
			}

			var reservedDateTime = request.Date.ToDateTime(request.Time);
			if (reservedDateTime < DateTime.Now)
			{
				throw new ArgumentException("Thời gian đặt bàn không được nằm trong quá khứ.");
			}

			// 2. Lấy thông tin bàn từ DB (kèm lịch đặt trước và đơn chưa thanh toán)
			var table = await _unitOfWork.GenericRepository<Ban>()
				.Query()
				.Include(t => t.ThongTinDatBans)
				.Include(t => t.DonHangs.Where(dh => dh.TrangThai == OrderEnum.Unpaid))
					.ThenInclude(dh => dh.ChiTietDonHangs)
						.ThenInclude(td => td.MaMonNavigation)
				.FirstOrDefaultAsync(b => b.MaBan == tableId, cancellationToken);

			if (table == null)
			{
				throw new KeyNotFoundException("Không tìm thấy bàn cần đặt.");
			}

			// 3. Kiểm tra RowVersion sớm để chống xung đột đồng thời
			if (rowVersion is { Length: > 0 } && !table.RowVersion.SequenceEqual(rowVersion))
			{
				var tableName = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan;
				throw new DbUpdateConcurrencyException($"Trạng thái {tableName} vừa được cập nhật bởi thao tác khác. Vui lòng tải lại trang và thử lại.");
			}

			// 4. Validate trạng thái bàn và trùng khung giờ đặt
			if (table.TrangThaiBan == TableEnum.Cleaning || table.TrangThaiBan == TableEnum.Maintenance)
			{
				throw new InvalidOperationException("Bàn đang dọn hoặc bảo trì nên không thể đặt trước.");
			}

			var hasDuplicateSlot = table.ThongTinDatBans
				.Any(r => r.Ngay == request.Date && r.Gio == request.Time);
			if (hasDuplicateSlot)
			{
				throw new InvalidOperationException($"Bàn đã có lịch đặt trước vào lúc {request.Time:HH:mm} ngày {request.Date:dd/MM/yyyy}.");
			}

			// 5. Lấy thông tin nhân viên thao tác để ghi lịch sử
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			ThongTinDatBan newReservation;

			// 6. Thực hiện đặt bàn trong Transaction
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				var newReservationId = await GenerateNextReservationIdAsync(cancellationToken);

				newReservation = new ThongTinDatBan
				{
					MaDatBan = newReservationId,
					MaBan = table.MaBan,
					KhachHang = customerName,
					SoDienThoai = phoneNumber,
					Ngay = request.Date,
					Gio = request.Time
				};

				await _unitOfWork.GenericRepository<ThongTinDatBan>().AddAsync(newReservation, cancellationToken);
				table.ThongTinDatBans.Add(newReservation);

				// Chỉ chuyển sang Đã đặt nếu bàn đang Trống; nếu đang có khách/đang dùng thì giữ nguyên
				if (table.TrangThaiBan == TableEnum.Available)
				{
					table.TrangThaiBan = TableEnum.Reserved;
				}

				_unitOfWork.GenericRepository<Ban>().MarkPropertyModified(table, nameof(Ban.TrangThaiBan));

				if (rowVersion is { Length: > 0 })
				{
					_unitOfWork.GenericRepository<Ban>().SetOriginalRowVersion(table, rowVersion);
				}

				// Lấy mã hành động đặt bàn từ DB (tự thêm nếu chưa có) và ghi lịch sử
				var reserveActionCode = await GetOrCreateActionCodeAsync(
					TableActionEnum.ReserveTable,
					cancellationToken);

				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = reserveActionCode,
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

			return new ReserveTableDTO
			{
				Table = MapToTableDTO(table, table.DonHangs),
				Reservation = new ReservationDTO
				{
					ReservationId = newReservation.MaDatBan,
					TableId = newReservation.MaBan,
					CustomerName = newReservation.KhachHang,
					PhoneNumber = newReservation.SoDienThoai,
					Date = newReservation.Ngay,
					Time = newReservation.Gio
				},
				EmployeeId = employeeId?.ToString()
			};
		}

		/// <summary>
		/// Lấy MaHanhDong từ bảng HanhDong trong DB theo TableActionEnum; nếu chưa có sẽ tự sinh mã HDxx và thêm mới vào DB
		/// </summary>
		private async Task<string> GetOrCreateActionCodeAsync(
			TableActionEnum actionType,
			CancellationToken cancellationToken)
		{
			var actionName = actionType.GetDisplayName();
			var description = actionType.GetDescription();

			var actions = await _unitOfWork.GenericRepository<HanhDong>()
				.Query()
				.AsNoTracking()
				.ToListAsync(cancellationToken);

			var existing = actions.FirstOrDefault(hd =>
				string.Equals(hd.TenHanhDong?.Trim(), actionName, StringComparison.OrdinalIgnoreCase));

			if (existing != null)
			{
				return existing.MaHanhDong;
			}

			var maxNumber = 0;
			foreach (var item in actions)
			{
				var id = item.MaHanhDong;
				if (!string.IsNullOrWhiteSpace(id)
					&& id.StartsWith("HD", StringComparison.OrdinalIgnoreCase)
					&& id.Length > 2
					&& int.TryParse(id.Substring(2), out var number)
					&& number > maxNumber)
				{
					maxNumber = number;
				}
			}

			var newCode = $"HD{maxNumber + 1:D2}";

			await _unitOfWork.GenericRepository<HanhDong>().AddAsync(new HanhDong
			{
				MaHanhDong = newCode,
				TenHanhDong = actionName,
				MoTa = description
			}, cancellationToken);

			return newCode;
		}

		/// <summary>
		/// Sinh mã đặt bàn mới theo định dạng DBxxxx (ví dụ: DB0008)
		/// </summary>
		private async Task<string> GenerateNextReservationIdAsync(CancellationToken cancellationToken)
		{
			var existingIds = await _unitOfWork.GenericRepository<ThongTinDatBan>()
				.Query()
				.AsNoTracking()
				.Where(db => db.MaDatBan.StartsWith("DB"))
				.Select(db => db.MaDatBan)
				.ToListAsync(cancellationToken);

			var maxNumber = 0;
			foreach (var id in existingIds)
			{
				if (id.Length > 2 && int.TryParse(id.Substring(2), out var number) && number > maxNumber)
				{
					maxNumber = number;
				}
			}

			return $"DB{maxNumber + 1:D4}";
		}






		/// <summary>
		/// Mapping table
		/// </summary>
		/// <param name="table"></param>
		/// <param name="unpaidOrders"></param>
		/// <returns></returns>
		private static TableDTO MapToTableDTO(Ban table, IEnumerable<DonHang> unpaidOrders)
		{
			return new TableDTO
			{
				Id = table.MaBan,
				Name = string.IsNullOrWhiteSpace(table.TenBan) ? table.MaBan : table.TenBan,
				Status = table.TrangThaiBan,
				RowVersion = table.RowVersion,
				OrderedItems = unpaidOrders
					.SelectMany(dh => dh.ChiTietDonHangs)
					.GroupBy(ct => new
					{
						ct.MaMon,
						TenMon = ct.MaMonNavigation?.TenMon ?? ct.MaMon,
						ct.DonGia
					})
					.Select(g => new OrderedItemDTO
					{
						DishId = g.Key.MaMon,
						DishName = g.Key.TenMon,
						Quantity = g.Sum(x => x.SoLuong),
						UnitPrice = g.Key.DonGia
					})
					.ToList(),
				Reservations = table.ThongTinDatBans
					.OrderBy(r => r.Ngay)
					.ThenBy(r => r.Gio)
					.Select(r => new ReservationDTO
					{
						ReservationId = r.MaDatBan,
						TableId = r.MaBan,
						CustomerName = r.KhachHang,
						Date = r.Ngay,
						Time = r.Gio,
						PhoneNumber = r.SoDienThoai
					})
					.ToList()
			};
		}
	}
}
