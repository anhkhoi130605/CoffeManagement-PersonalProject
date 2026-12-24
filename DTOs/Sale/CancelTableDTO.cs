namespace CoffeManagement.DTOs.Sale
{
	public class CancelTableDTO
	{
		public TableDTO? Table { get; set; }
		public List<OrderedItemDTO> CancelledItems { get; set; } = new();
		public int CancelledOrderCount { get; set; }
		public string? EmployeeId { get; set; }
	}
}
