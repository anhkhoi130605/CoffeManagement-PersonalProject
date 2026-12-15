using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Employees
{
	public interface IEmployeeService
	{
		Task<UserDTO> GetAllUserProfileAsync(string username, CancellationToken cancellationToken);
	}
}