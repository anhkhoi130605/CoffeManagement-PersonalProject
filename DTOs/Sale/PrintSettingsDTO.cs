namespace CoffeManagement.DTOs.Sale
{
	/// <summary>
	/// Cài đặt in ấn hóa đơn (Khổ giấy, Máy in, Giới hạn in)
	/// </summary>
	public class PrintSettingsDTO
	{
		public int? SettingId { get; set; }
		public string? PaperSize { get; set; }
		public string? PrinterName { get; set; }
		public int PrintLimit { get; set; } = 3;
		public string? EmployeeId { get; set; }
	}
}
