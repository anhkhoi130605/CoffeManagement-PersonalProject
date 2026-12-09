namespace CoffeManagement.DTOs
{
	public class LoginResultDTO
	{
		public bool IsSuccess { get; set; }
		public string? Message { get; set; }

		public static LoginResultDTO Success(string message) => new()
		{
			IsSuccess = true,
			Message = message
		};

		public static LoginResultDTO Fail(string message) => new()
		{
			IsSuccess = false,
			Message = message
		};
	}
}
