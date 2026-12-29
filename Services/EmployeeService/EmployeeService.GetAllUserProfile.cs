using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.EmployeeService
{
	public partial class EmployeeService
	{
		/// <summary>
		/// Lấy tất cả danh sách user
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<UserDTO>> GetAllUserProfileAsync(CancellationToken cancellationToken)
		{
			var existinguser = await _unitOfWork.GenericRepository<NhanVien>()
				.GetAllAsync(cancellationToken, x => x.MaChucVuNavigation!);
			var dto = existinguser.Select(x => new UserDTO
			{
				FullName = x.HoVaTen,
				Address = x.DiaChi,
				PhoneNumber = x.SoDienThoai,
				Username = x.TenDangNhap,
				RoleId = x.MaChucVu,
				Role = x.MaChucVuNavigation?.TenChucVu ?? x.MaChucVu,
				Salary = x.MaChucVuNavigation?.Luong,
				IsActive = x.IsActive
			}).ToList();
			return dto;
		}
	}
}
