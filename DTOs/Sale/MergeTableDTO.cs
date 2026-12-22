namespace CoffeManagement.DTOs.Sale
{
	public class MergeTableDTO
	{
		public List<TableDTO?> FromListTable { get; set; } = new();
		public TableDTO? ToTable { get; set; }
		public string? EmployeeId { get; set; }
	}	
}
