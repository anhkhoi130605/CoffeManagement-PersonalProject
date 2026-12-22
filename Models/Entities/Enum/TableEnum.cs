using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities.Enum
{
	/// <summary>
	/// Các trạng thái của 1 bàn trong quán cà phê
	/// </summary>
	public enum TableEnum
	{
		/// <summary>
		/// Bàn trống, sẵn sàng đón khách
		/// </summary>
		[Display(Name = "Trống")]
		Available,

		/// <summary>
		/// Bàn đang có khách ngồi
		/// </summary>
		[Display(Name = "Có khách")]
		Occupied,

		/// <summary>
		/// Bàn đang được sử dụng / đang phục vụ món
		/// </summary>
		[Display(Name = "Đang dùng")]
		InUse,

		/// <summary>
		/// Bàn đã được khách đặt trước
		/// </summary>
		[Display(Name = "Đã đặt")]
		Reserved,

		/// <summary>
		/// Khách vừa rời đi, bàn đang chờ dọn
		/// </summary>
		[Display(Name = "Đang dọn")]
		Cleaning,

		/// <summary>
		/// Bàn tạm ngưng sử dụng (hỏng, bảo trì...)
		/// </summary>
		[Display(Name = "Bảo trì")]
		Maintenance 
	}
}
