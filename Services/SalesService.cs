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
