using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService
	{
		/// <summary>
		/// Lấy thông tin chi tiết 1 user theo UserName để chỉnh sửa
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<UpdateUserDTO?> GetUserByUserNameAsync(string userName, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName)) return null;
			userName = userName.Trim();
			var existingUser = await _unitOfWork.GenericRepository<NhanVien>()
				.Query()
				.Include(x => x.MaChucVuNavigation)
				.FirstOrDefaultAsync(x => x.TenDangNhap == userName, cancellationToken);

			if (existingUser == null)
			{
				return null;
			}

			return new UpdateUserDTO
			{
				FullName = existingUser.HoVaTen,
				RoleId = existingUser.MaChucVu,
				Role = existingUser.MaChucVu,
				Address = existingUser.DiaChi,
				PhoneNumber = existingUser.SoDienThoai,
				Username = existingUser.TenDangNhap,
				Salary = existingUser.MaChucVuNavigation?.Luong,
				AvatarUrl = existingUser.AvatarUrl,
				IsActive = existingUser.IsActive,
				RowVersion = existingUser.RowVersion
			};
		}
	}
}
