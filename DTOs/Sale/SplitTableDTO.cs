namespace CoffeManagement.DTOs.Sale
{
	public class SplitTableDTO
	{
		public TableDTO? FromTable { get; set; }
		public TableDTO? ToTable { get; set; }
		public List<OrderedItemDTO> SplitItems { get; set; } = new();
		public string? EmployeeId { get; set; }
	}
}
