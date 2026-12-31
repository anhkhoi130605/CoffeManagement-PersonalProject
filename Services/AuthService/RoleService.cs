using CoffeManagement.Interfaces.Users;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.AuthService
{
	public class RoleService : IRoleServices
	{
		private readonly IUnitOfWork _unitOfWork;
		public RoleService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
		/// <summary>
		/// Lấy tất cả các role trong hệ thống
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="NotImplementedException"></exception>
		public async Task<List<ChucVu>> GetAllRolesAsync(CancellationToken cancellationToken)
		{
			var roles = await _unitOfWork.GenericRepository<ChucVu>().GetAllAsync(cancellationToken);
			return roles.ToList();
		}
	}
}
