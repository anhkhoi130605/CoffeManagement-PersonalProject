using CoffeManagement.DTOs.User;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Profile
{
	public interface IProfileService
	{
		Task<UserDTO> GetUserProfileAsync(string username, CancellationToken cancellationToken);
		Task<UpdateUserDTO> UpdateUserProfileAsync(string username, UpdateUserDTO updateUserDTO, CancellationToken cancellationToken);
	}
}