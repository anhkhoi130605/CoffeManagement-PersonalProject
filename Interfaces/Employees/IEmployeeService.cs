using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Employees
{
	public interface IEmployeeService
	{
		Task<List<UserDTO>> GetAllUserProfileAsync(CancellationToken cancellationToken);
		Task<UserDTO> AddUser(CreateUserDTO user, CancellationToken cancellationToken);
	}
}