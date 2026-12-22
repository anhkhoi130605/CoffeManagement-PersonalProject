namespace CoffeManagement.DTOs.Sale
{
	/// <summary>
	/// Thông tin món đã gọi của một bàn
	/// </summary>
	public class OrderedItemDTO
	{
		public string? DishId { get; set; }
		public string DishName { get; set; } = string.Empty;
		public int Quantity { get; set; }
		public decimal UnitPrice { get; set; }
	}
}
