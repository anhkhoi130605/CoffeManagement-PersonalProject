namespace CoffeManagement.DTOs.Inventory
{
	public class InventoryItemDTO
	{
		public string? Name { get; set; }
		//Ngày nhập
		public DateTime? ImportDate { get; set; }
		//Ngày xuất
		public DateTime? ExportDate { get; set; }
		public decimal? Quantity { get; set; }
		//Đơn vị
		public string? Unit { get; set; }
		public decimal? Price { get; set; }
		public decimal? TotalPrice { get; set; }
	}
}
