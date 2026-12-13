using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.User
{
	public class UpdateUserDTO
	{
		public string? FullName { get; set; }

		public string? RoleId { get; set; }
		public string? Role { get; set; }
		public string? Address { get; set; }

		[RegularExpression(@"^0\d{9}$", ErrorMessage = "Phone number must start with 0 and have 10 digits")]
		public string? PhoneNumber { get; set; }

		[Range(0.00001, double.MaxValue, ErrorMessage = "Salary must be greater than 0")]
		public decimal? Salary { get; set; }
	}
}
