using System.ComponentModel.DataAnnotations;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.DTOs.User
{
	public class UpdateUserDTO
	{
		[Required(ErrorMessage = "Vui lòng nhập họ và tên")]
		public string? FullName { get; set; }

		public string? RoleId { get; set; }

		[Required(ErrorMessage = "Vui lòng chọn chức vụ")]
		public string? Role { get; set; }
		public string? Address { get; set; }
		[RegularExpression(@"^0\d{9}$", ErrorMessage = "Phone number must start with 0 and have 10 digits")]
		public string? PhoneNumber { get; set; }
		public string? Username { get; set; }
		public string? Password { get; set; }
		public string? NewPassword { get; set; }
		[Required]
		public byte[] RowVersion { get; set; } = Array.Empty<byte>();
		public decimal? Salary { get; set; }
		public IFormFile? Avatar { get; set; }
		public string? AvatarUrl { get; set; }
		public ISActive? IsActive { get; set; }
	}
}
