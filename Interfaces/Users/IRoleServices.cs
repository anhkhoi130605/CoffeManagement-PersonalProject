using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Users
{
	public interface IRoleServices
	{
		Task<List<ChucVu>> GetAllRolesAsync(CancellationToken cancellationToken);
	}
}
