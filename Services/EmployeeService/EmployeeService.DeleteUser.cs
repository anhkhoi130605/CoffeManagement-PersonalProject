using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService
	{
		/// <summary>
		/// Xóa 1 nhân viên (có kiểm soát đồng thời RowVersion)
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="rowVersion"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<DeleteUserDTO> DeleteUser(string userName, byte[]? rowVersion = null, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				throw new ArgumentException("Tên đăng nhập không hợp lệ.", nameof(userName));
			}

			userName = userName.Trim();

			var user = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.Include(x => x.MaChucVuNavigation)
				.FirstOrDefaultAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (user == null)
			{
				throw new KeyNotFoundException("Người dùng không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency)
			if (rowVersion == null || rowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (user.RowVersion == null || !user.RowVersion.SequenceEqual(rowVersion))
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			var avatarPublicId = user.AvatarPublicId;
			var result = new DeleteUserDTO
			{
				FullName = user.HoVaTen,
				Salary = user.MaChucVuNavigation?.Luong,
				Username = user.TenDangNhap,
				IsActive = user.IsActive,
				RowVersion = user.RowVersion
			};

			_unitOfWork.GenericRepository<NhanVien>().SetOriginalRowVersion(user, rowVersion);
			_unitOfWork.GenericRepository<NhanVien>().Delete(user);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã bị thay đổi hoặc xóa bởi người khác. Vui lòng tải lại trang và thử lại.", ex);
			}
			catch (DbUpdateException)
			{
				throw new InvalidOperationException("Không thể xóa nhân viên này vì đang có dữ liệu liên quan (đơn hàng, thu chi...).");
			}

			// Dọn ảnh trên Cloudinary sau khi đã xóa thành công khỏi DB
			if (!string.IsNullOrWhiteSpace(avatarPublicId))
			{
				await _photoService.DeleteImageAsync(avatarPublicId);
			}

			return result;
		}
	}
}
