namespace CoffeManagement.DTOs.Sale
{
	/// <summary>
	/// Kết quả sau khi thanh toán hóa đơn của bàn
	/// </summary>
	public class CheckoutDTO
	{
		public TableDTO? Table { get; set; }
		public List<string> PaidOrderIds { get; set; } = new();
		public List<OrderedItemDTO> PaidItems { get; set; } = new();
		public decimal TotalAmount { get; set; }
		public decimal CustomerPaid { get; set; }
		public decimal ChangeAmount { get; set; }
		public bool SetTableAvailable { get; set; }
		public DateTime PaidAt { get; set; }
		public string? EmployeeId { get; set; }
	}
}
