using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities.Enum
{
	/// <summary>
	/// Loại giao dịch xuất / nhập kho hàng (tương ứng cột Loai trong bảng ChiTietXuatNhapHang)
	/// </summary>
	public enum InventoryActionEnum
	{
		/// <summary>
		/// Nhập hàng hóa vào kho
		/// </summary>
		[Display(Name = "Nhập")]
		Import = 1,

		/// <summary>
		/// Xuất hàng hóa khỏi kho
		/// </summary>
		[Display(Name = "Xuất")]
		Export = 2
	}
}
