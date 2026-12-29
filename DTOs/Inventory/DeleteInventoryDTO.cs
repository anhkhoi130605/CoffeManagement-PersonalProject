namespace CoffeManagement.DTOs.Inventory
{
	public class DeleteInventoryDTO
	{
		public string? Id { get; set; }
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
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
