namespace CoffeManagement.DTOs.Sale
{
	public class TransferTableDTO
	{
		public TableDTO? FromTable { get; set; }
		public TableDTO? ToTable { get; set; }
		public string? EmployeeId { get; set; }
	}
}
