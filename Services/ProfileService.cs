using CoffeManagement.DTOs.User;
using CoffeManagement.Interfaces.Profile;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services
{
	public class ProfileService : IProfileService
	{
		private readonly IUnitOfWork _uow;
		public ProfileService(IUnitOfWork uow)
		{
			_uow = uow;
		}

		public Task<UserDTO> GetUserProfileAsync(string username, CancellationToken cancellationToken)
		{
			var user = _uow.GenericRepository<NhanVien>().Query().Include(x=> x.MaChucVuNavigation).FirstOrDefault(x => x.TenDangNhap == username);
			if (user == null) return null;
			var role = user.MaChucVuNavigation?.TenChucVu ?? user.MaChucVu;
			var salary = user.MaChucVuNavigation?.Luong;
			var dto = new UserDTO
			{
				FullName = user.HoVaTen,
				Address = user.DiaChi,
				PhoneNumber = user.SoDienThoai,
				Role = role,
				Salary = salary,
				Username = user.TenDangNhap
			};
			return Task.FromResult(dto);
		}
	}
}

		