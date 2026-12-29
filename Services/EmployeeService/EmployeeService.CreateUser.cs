using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService
	{
		/// <summary>
		/// Thêm mới User
		/// </summary>
		/// <param name="user"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		/// <exception cref="KeyNotFoundException"></exception>
		public async Task<UserDTO> AddUser(CreateUserDTO user, CancellationToken cancellationToken)
		{

			string? avatarUrl = null;
			string? avatarPublicId = null;

			var existingUser = await _unitOfWork.GenericRepository<NhanVien>().GetByUserNameAsync(x => x.TenDangNhap == user.Username, cancellationToken);
			if (existingUser != null)
			{
				throw new Exception("Tên đăng nhập đã tồn tại");
			}

			var chucVu = await _unitOfWork.GenericRepository<ChucVu>()
			.Query()
			.FirstOrDefaultAsync(x => x.MaChucVu == user.Role || x.TenChucVu == user.Role, cancellationToken);


			if (chucVu == null)
			{
				throw new KeyNotFoundException("Chức vụ không tồn tại.");
			}

			// Lấy thông số avatarUrl avatarPublicId đẩy lên cloudinary nếu có ảnh được gửi lên
			if (user.Avatar != null && user.Avatar.Length > 0)
			{
				var uploadResult = await _photoService.UploadPhotoAsync(user.Avatar, "employees", cancellationToken);
				avatarUrl = uploadResult.Url;
				avatarPublicId = uploadResult.PublicId;
			}

			var newUser = new NhanVien
			{
				MaNhanVien = Guid.NewGuid(),
				HoVaTen = user.FullName,
				DiaChi = user.Address,
				SoDienThoai = user.PhoneNumber,
				TenDangNhap = user.Username!,
				MatKhau = user.Password!,
				MaChucVu = chucVu.MaChucVu,
				AvatarUrl = avatarUrl,
				AvatarPublicId = avatarPublicId,
				IsActive = ISActive.Active,
				SoLanDangNhapSai = 0
			};


			await _unitOfWork.GenericRepository<NhanVien>().AddAsync(newUser, cancellationToken);
			try
			{
				await _unitOfWork.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
			{
				if (!string.IsNullOrWhiteSpace(avatarPublicId))
				{
					await _photoService.DeleteImageAsync(avatarPublicId);
				}

				throw new ConcurrencyConflictException("Tên đăng nhập vừa được người khác tạo cùng lúc. Vui lòng chọn tên đăng nhập khác.", ex);
			}

			return new UserDTO
			{
				FullName = newUser.HoVaTen,
				Address = newUser.DiaChi,
				PhoneNumber = newUser.SoDienThoai,
				Username = newUser.TenDangNhap,
				RoleId = chucVu.MaChucVu,
				Role = chucVu.TenChucVu,
				Salary = chucVu.Luong,
				IsActive = newUser.IsActive
			};
		}
	}
}
