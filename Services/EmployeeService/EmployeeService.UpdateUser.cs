using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService
	{
		/// <summary>
		/// Cập nhật thông tin user
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="userDto"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="ArgumentException"></exception>
		/// <exception cref="KeyNotFoundException"></exception>
		/// <exception cref="InvalidOperationException"></exception>
		public async Task<UpdateUserDTO> UpdateUser(string userName, UpdateUserDTO userDto, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				throw new ArgumentException("Tên đăng nhập không hợp lệ.", nameof(userName));
			}

			userName = userName.Trim();

			var existingUser = await _unitOfWork.GenericRepository<NhanVien>()
				.GetByUserNameAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (existingUser == null)
			{
				throw new KeyNotFoundException("Nhân viên không tồn tại.");
			}

			// Kiểm tra khóa lạc quan (Optimistic Concurrency) sớm trước khi xử lý upload ảnh
			if (userDto.RowVersion == null || userDto.RowVersion.Length == 0)
			{
				throw new InvalidOperationException("Thiếu thông tin phiên bản dữ liệu. Vui lòng tải lại trang và thử lại.");
			}

			if (existingUser.RowVersion == null || !existingUser.RowVersion.SequenceEqual(userDto.RowVersion))
			{
				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.");
			}

			var chucVu = await _unitOfWork.GenericRepository<ChucVu>()
				.Query()
				.FirstOrDefaultAsync(x =>
					x.MaChucVu == userDto.Role ||
					x.TenChucVu == userDto.Role ||
					(!string.IsNullOrWhiteSpace(userDto.RoleId) && x.MaChucVu == userDto.RoleId),
					cancellationToken);

			if (chucVu == null)
			{
				throw new KeyNotFoundException("Chức vụ không tồn tại.");
			}

			// Kiểm tra trùng tên đăng nhập nếu có thay đổi
			if (!string.IsNullOrWhiteSpace(userDto.Username))
			{
				var newUsername = userDto.Username.Trim();
				if (!string.Equals(newUsername, existingUser.TenDangNhap, StringComparison.OrdinalIgnoreCase))
				{
					var duplicateUser = await _unitOfWork.GenericRepository<NhanVien>()
						.GetByUserNameAsync(x => x.TenDangNhap == newUsername && x.MaNhanVien != existingUser.MaNhanVien, cancellationToken);

					if (duplicateUser != null)
					{
						throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");
					}

					existingUser.TenDangNhap = newUsername;
				}
			}

			// Đổi mật khẩu nếu có nhập mật khẩu mới
			if (!string.IsNullOrWhiteSpace(userDto.NewPassword))
			{
				if (!string.IsNullOrWhiteSpace(userDto.Password) && existingUser.MatKhau != userDto.Password)
				{
					throw new InvalidOperationException("Mật khẩu hiện tại không chính xác.");
				}

				existingUser.MatKhau = userDto.NewPassword;
			}

			// Cập nhật avatar lên Cloudinary nếu có ảnh mới
			string? oldAvatarPublicId = null;
			string? newAvatarPublicId = null;
			if (userDto.Avatar != null && userDto.Avatar.Length > 0)
			{
				oldAvatarPublicId = existingUser.AvatarPublicId;
				var uploadResult = await _photoService.UploadPhotoAsync(userDto.Avatar, "employees", cancellationToken);
				existingUser.AvatarUrl = uploadResult.Url;
				existingUser.AvatarPublicId = uploadResult.PublicId;
				newAvatarPublicId = uploadResult.PublicId;
			}

			existingUser.HoVaTen = userDto.FullName?.Trim() ?? existingUser.HoVaTen;
			existingUser.DiaChi = userDto.Address?.Trim();
			existingUser.SoDienThoai = userDto.PhoneNumber?.Trim();
			existingUser.MaChucVu = chucVu.MaChucVu;

			if (userDto.IsActive.HasValue)
			{
				existingUser.IsActive = userDto.IsActive.Value;
			}

			_unitOfWork.GenericRepository<NhanVien>().Update(existingUser);
			_unitOfWork.GenericRepository<NhanVien>().SetOriginalRowVersion(existingUser, userDto.RowVersion);

			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				// Dọn ảnh mới đã upload nếu lưu DB thất bại do xung đột dữ liệu
				if (!string.IsNullOrWhiteSpace(newAvatarPublicId))
				{
					await _photoService.DeleteImageAsync(newAvatarPublicId);
				}

				throw new ConcurrencyConflictException("Dữ liệu nhân viên đã được người khác cập nhật trước đó. Vui lòng tải lại trang và thử lại.", ex);
			}

			// Xóa ảnh cũ trên Cloudinary sau khi đã lưu DB thành công
			if (!string.IsNullOrWhiteSpace(oldAvatarPublicId))
			{
				await _photoService.DeleteImageAsync(oldAvatarPublicId);
			}

			return new UpdateUserDTO
			{
				FullName = existingUser.HoVaTen,
				RoleId = chucVu.MaChucVu,
				Role = chucVu.TenChucVu,
				Address = existingUser.DiaChi,
				PhoneNumber = existingUser.SoDienThoai,
				Username = existingUser.TenDangNhap,
				Salary = chucVu.Luong,
				AvatarUrl = existingUser.AvatarUrl,
				IsActive = existingUser.IsActive,
				RowVersion = existingUser.RowVersion
			};
		}
	}
}
