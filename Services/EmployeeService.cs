using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Interfaces.Employees
{
	public class EmployeeService : IEmployeeService
	{
		private readonly IUnitOfWork _unitOfWork;
		public EmployeeService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
		public Task<UserDTO> GetAllUserProfileAsync(string username, CancellationToken cancellationToken)
		{
			var user = _unitOfWork.GenericRepository<NhanVien>().Query().FirstOrDefault(x => x.TenDangNhap == username);
		}
	}
}