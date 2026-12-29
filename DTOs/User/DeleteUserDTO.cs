using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.DTOs.User
{
	public class DeleteUserDTO
	{
		public string? FullName { get; set; }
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
