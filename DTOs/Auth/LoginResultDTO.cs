namespace CoffeManagement.DTOs.Auth
{
	public class LoginResultDTO
	{
		public bool IsSuccess { get; set; }
		public string? Message { get; set; }
		public string? Username { get; set; }
		public string? FullName { get; set; }
		public string? Role { get; set; }

		public static LoginResultDTO Success(string message, string username, string fullName, string? role) => new()
		{
			IsSuccess = true,
			Message = message,
			Username = username,
			FullName = fullName,
			Role = role
		};

		public static LoginResultDTO Fail(string message) => new()
		{
			IsSuccess = false,
			Message = message
		};
	}
}
