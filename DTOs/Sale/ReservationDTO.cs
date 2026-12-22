namespace CoffeManagement.DTOs.Sale
{
	/// <summary>
	/// Thông tin đặt trước
	/// </summary>
	public class ReservationDTO
	{
		public string? ReservationId { get; set; }   // MaDatBan
		public string? TableId { get; set; }         // MaBan
		public string CustomerName { get; set; } = string.Empty; // KhachHang
		public string PhoneNumber { get; set; } = string.Empty;  // SoDienThoai
		public DateOnly Date { get; set; }           // Ngay  (bind thẳng <input type="date">)
		public TimeOnly Time { get; set; }           // Gio   (bind thẳng <input type="time">)

		// Property chỉ đọc để hiển thị gọn đúng mẫu: "Lê Na, 10h 25/12/2014"
		public string DisplayText =>$"{CustomerName}, {(Time.Minute == 0 ? $"{Time.Hour}h" : $"{Time.Hour}h{Time.Minute:00}")} {Date:dd/MM/yyyy}";
	}
}
