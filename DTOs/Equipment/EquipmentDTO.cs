namespace CoffeManagement.DTOs.Equipment
{
	public class EquipmentDTO
	{
		public string? Id { get; set; }
		public string? Name { get; set; }
		public DateOnly PurchaseDate { get; set; }
		public int Quantity { get; set; }
		public decimal UnitPrice { get; set; }
		public decimal TotalPrice { get; set; }
	}
}
