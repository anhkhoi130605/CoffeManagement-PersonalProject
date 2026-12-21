using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities.Enum
{
	/// <summary>
	/// Các trạng thái của 1 bàn trong quán cà phê
	/// </summary>
	public enum TableStatus
	{
		/// <summary>
		/// Bàn trống, sẵn sàng đón khách
		/// </summary>
		[Display(Name = "Trống")]
		Available = 0,

		/// <summary>
		/// Bàn đang có khách ngồi
		/// </summary>
		[Display(Name = "Có khách")]
		Occupied = 1,

		/// <summary>
		/// Bàn đang được sử dụng / đang phục vụ món
		/// </summary>
		[Display(Name = "Đang dùng")]
		InUse = 2,

		/// <summary>
		/// Bàn đã được khách đặt trước
		/// </summary>
		[Display(Name = "Đã đặt")]
		Reserved = 3,

		/// <summary>
		/// Khách vừa rời đi, bàn đang chờ dọn
		/// </summary>
		[Display(Name = "Đang dọn")]
		Cleaning = 4,

		/// <summary>
		/// Bàn tạm ngưng sử dụng (hỏng, bảo trì...)
		/// </summary>
		[Display(Name = "Bảo trì")]
		Maintenance = 5
	}
}
