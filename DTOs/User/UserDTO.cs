using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.DTOs.User
{
	public class UserDTO
	{
		public string? FullName { get; set; }
		public string? Address	{ get; set; }
		public string? PhoneNumber { get; set; }
		public string? RoleId { get; set; }
		public string? Role { get; set; }
		public Decimal? Salary { get; set; }
		public string? Username { get; set; }
		public ISActive IsActive { get; set; }
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
