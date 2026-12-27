namespace CoffeManagement.DTOs.Sale
{
	public class MenuItemDTO
	{
		public string DishId { get; set; } = string.Empty;
		public string Name { get; set; } = string.Empty;
		public int? OrderNumber { get; set; }
		public decimal UnitPrice { get; set; }
	}
}
