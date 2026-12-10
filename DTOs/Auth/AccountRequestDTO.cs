using static CoffeManagement.Models.Entities.Enum.UserEnum;


namespace CoffeManagement.DTOs.Auth
{
	public class AccountRequestDTO
	{
		public string? Username { get; set; }
		public string? Password { get; set; }
		public string? Role { get; set; }
		public ISActive IsActive{ get; set; }
	}
}
