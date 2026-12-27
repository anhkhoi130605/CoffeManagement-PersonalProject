namespace CoffeManagement.DTOs.Sale
{
	/// <summary>
	/// Kết quả sau khi gọi món cho bàn
	/// </summary>
	public class OrderMenuDTO
	{
		public TableDTO? Table { get; set; }
		public string OrderId { get; set; } = string.Empty;
		public List<OrderedItemDTO> OrderedItems { get; set; } = new();
		public decimal AddedAmount { get; set; }
		public decimal TotalOrderAmount { get; set; }
		public string? EmployeeId { get; set; }
	}
}
