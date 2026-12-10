using CoffeManagement.DTOs.Auth;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Interfaces.Users
{
	public interface IUserServices
	{
		public Task<LoginResultDTO> LoginAsync(AccountRequestDTO request,NhanVien users,CancellationToken cancellationToken);
	}
}
