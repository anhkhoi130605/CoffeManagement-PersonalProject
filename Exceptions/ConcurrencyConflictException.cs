namespace CoffeManagement.Exceptions
{
	/// <summary>
	/// Ngoại lệ nghiệp vụ xảy ra khi xung đột cập nhật hoặc xóa đồng thời (Optimistic Concurrency / RowVersion).
	/// </summary>
	public class ConcurrencyConflictException : Exception
	{
		public ConcurrencyConflictException(string message) : base(message)
		{
		}

		public ConcurrencyConflictException(string message, Exception innerException) : base(message, innerException)
		{
		}
	}
}
