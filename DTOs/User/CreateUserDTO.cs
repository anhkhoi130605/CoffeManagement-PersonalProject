using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.User
{
	public class CreateUserDTO
	{
		[Required(ErrorMessage = "Vui lòng nhập họ và tên")]
		public string? FullName { get; set; }
		public string? Address { get; set; }

		[Required(ErrorMessage = "Vui lòng chọn chức vụ")]
		public string? Role { get; set; }
		public Decimal? Salary { get; set; }

		[Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
		[RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và gồm 10 chữ số")]
		public string? PhoneNumber { get; set; }

		[Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
		public string? Username { get; set; }

		[Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
		public string? Password { get; set; }
		public IFormFile? Avatar { get; set; }
	}
}
