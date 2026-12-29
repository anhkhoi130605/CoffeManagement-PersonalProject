using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Employees
{
	public interface IEmployeeService
	{
		Task<List<UserDTO>> GetAllUserProfileAsync(CancellationToken cancellationToken);
		Task<UpdateUserDTO?> GetUserByUserNameAsync(string userName, CancellationToken cancellationToken);
		Task<UserDTO> AddUser(CreateUserDTO user, CancellationToken cancellationToken);
		Task<UpdateUserDTO> UpdateUser(string userName, UpdateUserDTO user, CancellationToken cancellationToken);
		Task<DeleteUserDTO> DeleteUser(string userName, byte[]? rowVersion = null, CancellationToken cancellationToken = default);
	}
}