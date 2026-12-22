using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities.Enum
{
	/// <summary>
	/// Các trạng thái của một đơn hàng trong quán cà phê
	/// </summary>
	public enum OrderEnum
	{
		/// <summary>
		/// Đơn hàng đang mở, khách chưa thanh toán
		/// </summary>
		[Display(Name = "Chưa thanh toán")]
		Unpaid = 0,

		/// <summary>
		/// Đơn hàng đã thanh toán hoàn tất
		/// </summary>
		[Display(Name = "Đã thanh toán")]
		Paid = 1,

		/// <summary>
		/// Đơn hàng đã bị hủy (ví dụ khi hủy bàn)
		/// </summary>
		[Display(Name = "Đã hủy")]
		Cancelled = 2
	}
}
