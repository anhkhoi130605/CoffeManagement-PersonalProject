using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities.Enum
{
	/// <summary>
	/// Các hành động thao tác bàn (tương ứng bảng HanhDong trong DB)
	/// </summary>
	public enum TableActionEnum
	{
		[Display(Name = "Đặt bàn", Description = "Khách đặt bàn")]
		ReserveTable = 1,

		[Display(Name = "Chuyển bàn", Description = "Chuyển khách sang bàn khác")]
		TransferTable = 2,

		[Display(Name = "Gộp bàn", Description = "Gộp các bàn")]
		MergeTable = 3,

		[Display(Name = "Tách bàn", Description = "Tách bàn đang sử dụng")]
		SplitTable = 4,

		[Display(Name = "Hủy bàn", Description = "Hủy bàn và toàn bộ đơn chưa thanh toán")]
		CancelTable = 5,

		[Display(Name = "Gọi món", Description = "Chọn thực đơn và gọi món cho bàn")]
		OrderMenu = 6,

		[Display(Name = "Thanh toán", Description = "Thanh toán hóa đơn cho bàn")]
		Checkout = 7
	}
}
