using CoffeManagement.DTOs.Sale;
using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.5 Quản lý bán hàng (UC04).
	/// Chức năng: Quản lý bàn (xem, chuyển, gộp, tách, hủy, đặt bàn), gọi món, thanh toán hóa đơn và cài đặt in ấn (Ban, DonHang, ChiTietDonHang, ThongTinDatBan, LichSuThaoTacBan, CaiDatInAn).
	/// </summary>
	public class SalesService : ISalesService
	{
		private const string ActionTransferTable = "HD02";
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

				// 3. Ghi lịch sử thao tác chuyển bàn (HD02)
				await _unitOfWork.GenericRepository<LichSuThaoTacBan>().AddAsync(new LichSuThaoTacBan
				{
					MaHanhDong = ActionTransferTable,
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
