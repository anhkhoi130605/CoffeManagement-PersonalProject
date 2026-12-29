using CoffeManagement.DTOs.Sale;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
	/// Quản lý cài đặt in ấn hóa đơn theo nhân viên (bảng CaiDatInAn)
	/// </summary>
	public partial class SaleService
	{
		

		/// <summary>
		/// Lấy cấu hình in ấn hiện tại của nhân viên (trả về null nếu DB chưa có cài đặt)
		/// </summary>
		public async Task<PrintSettingsDTO?> GetPrintSettingsAsync(
			string? username = null,
			CancellationToken cancellationToken = default)
		{
			Guid? employeeId = null;
			if (!string.IsNullOrWhiteSpace(username))
			{
				var employee = await _unitOfWork.GenericRepository<NhanVien>()
					.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);
				employeeId = employee?.MaNhanVien;
			}

			CaiDatInAn? existing = null;
			if (employeeId.HasValue)
			{
				existing = await _unitOfWork.GenericRepository<CaiDatInAn>()
					.Query()
					.AsNoTracking()
					.Where(c => c.MaNhanVien == employeeId.Value)
					.OrderByDescending(c => c.MaCaiDat)
					.FirstOrDefaultAsync(cancellationToken);
			}

			existing ??= await _unitOfWork.GenericRepository<CaiDatInAn>()
				.Query()
				.AsNoTracking()
				.OrderByDescending(c => c.MaCaiDat)
				.FirstOrDefaultAsync(cancellationToken);

			if (existing == null)
			{
				return null;
			}

			return new PrintSettingsDTO
			{
				SettingId = existing.MaCaiDat,
				PaperSize = existing.KhoGiay?.Trim(),
				PrinterName = existing.MayIn?.Trim(),
				PrintLimit = existing.GioiHanIn ?? 1,
				EmployeeId = existing.MaNhanVien.ToString(),
				RowVersion = existing.RowVersion
			};
		}

		/// <summary>
		/// Lưu (thêm mới hoặc cập nhật) cài đặt in ấn hóa đơn cho nhân viên đang đăng nhập
		/// </summary>
		public async Task<PrintSettingsDTO> SavePrintSettingsAsync(
			PrintSettingsDTO request,
			string? username = null,
			CancellationToken cancellationToken = default)
		{
			// 1. Validate đầu vào
			if (request == null)
			{
				throw new ArgumentException("Vui lòng nhập đầy đủ thông tin cài đặt in ấn.");
			}

			if (string.IsNullOrWhiteSpace(request.PaperSize))
			{
				throw new ArgumentException("Vui lòng chọn khổ giấy.");
			}

			if (string.IsNullOrWhiteSpace(request.PrinterName))
			{
				throw new ArgumentException("Vui lòng chọn máy in.");
			}

			var paperSize = request.PaperSize.Trim();
			var printerName = request.PrinterName.Trim();

			if (paperSize.Length > 20)
			{
				throw new ArgumentException("Khổ giấy không được vượt quá 20 ký tự.");
			}

			if (printerName.Length > 100)
			{
				throw new ArgumentException("Tên máy in không được vượt quá 100 ký tự.");
			}

			if (request.PrintLimit < 1 || request.PrintLimit > 99)
			{
				throw new ArgumentException("Giới hạn in phải nằm trong khoảng từ 1 đến 99.");
			}

			// 2. Xác định nhân viên đang đăng nhập (FK bắt buộc của CaiDatInAn)
			if (string.IsNullOrWhiteSpace(username))
			{
				throw new InvalidOperationException("Không xác định được nhân viên đang đăng nhập để lưu cài đặt in ấn.");
			}

			var employee = await _unitOfWork.GenericRepository<NhanVien>()
				.GetByUserNameAsync(nv => nv.TenDangNhap == username, cancellationToken);

			if (employee == null)
			{
				throw new KeyNotFoundException("Không tìm thấy thông tin nhân viên đang đăng nhập.");
			}

			CaiDatInAn entity;
			var isNewEntity = false;

			// 3. Thêm mới hoặc cập nhật trong Transaction (có kiểm soát đồng thời RowVersion)
			await _unitOfWork.BeginTransactionAsync(cancellationToken);
			try
			{
				var existing = await _unitOfWork.GenericRepository<CaiDatInAn>()
					.Query()
					.Where(c => c.MaNhanVien == employee.MaNhanVien)
					.OrderByDescending(c => c.MaCaiDat)
					.FirstOrDefaultAsync(cancellationToken);

				if (existing != null)
				{
					if (request.RowVersion != null && request.RowVersion.Length > 0)
					{
						if (existing.RowVersion == null || !existing.RowVersion.SequenceEqual(request.RowVersion))
						{
							throw new ConcurrencyConflictException("Cài đặt in ấn vừa được cập nhật từ phiên khác. Vui lòng tải lại trang và thử lại.");
						}
					}

					existing.KhoGiay = paperSize;
					existing.MayIn = printerName;
					existing.GioiHanIn = request.PrintLimit;

					var expectedRowVersion = request.RowVersion != null && request.RowVersion.Length > 0
						? request.RowVersion
						: existing.RowVersion;
					_unitOfWork.GenericRepository<CaiDatInAn>().SetOriginalRowVersion(existing, expectedRowVersion);
					entity = existing;
				}
				else
				{
					isNewEntity = true;
					entity = new CaiDatInAn
					{
						KhoGiay = paperSize,
						MayIn = printerName,
						GioiHanIn = request.PrintLimit,
						MaNhanVien = employee.MaNhanVien
					};
					await _unitOfWork.GenericRepository<CaiDatInAn>().AddAsync(entity, cancellationToken);
				}

				await _unitOfWork.CommitTransactionAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw new ConcurrencyConflictException("Cài đặt in ấn vừa được cập nhật từ phiên khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException ex) when (isNewEntity && ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw new ConcurrencyConflictException("Cài đặt in ấn vừa được tạo từ phiên khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch
			{
				await _unitOfWork.RollbackTransactionAsync(cancellationToken);
				throw;
			}

			return new PrintSettingsDTO
			{
				SettingId = entity.MaCaiDat,
				PaperSize = entity.KhoGiay ?? paperSize,
				PrinterName = entity.MayIn ?? printerName,
				PrintLimit = entity.GioiHanIn ?? request.PrintLimit,
				EmployeeId = entity.MaNhanVien.ToString(),
				RowVersion = entity.RowVersion
			};
		}
	}
}
