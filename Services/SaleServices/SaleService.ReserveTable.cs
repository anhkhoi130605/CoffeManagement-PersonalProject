using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CoffeManagement.Services.SaleServices
{
	public partial class SaleService
	{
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
	}
}
