using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Interfaces.Employees
{
	public class EmployeeService : IEmployeeService
	{
		private readonly IUnitOfWork _unitOfWork;
		public EmployeeService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
		public async Task<List<UserDTO>> GetAllUserProfileAsync(CancellationToken cancellationToken)
		{
			var user = await _unitOfWork.GenericRepository<NhanVien>()
			.GetAllAsync(cancellationToken, x => x.MaChucVuNavigation);
			var dto = user.Select(x => new UserDTO
			{
				FullName = x.HoVaTen,
				Role = x.MaChucVuNavigation?.TenChucVu ?? x.MaChucVu,
				Salary = x.MaChucVuNavigation?.Luong,
				IsActive = x.IsActive
			}).ToList();
			return dto;
		}
	}
}