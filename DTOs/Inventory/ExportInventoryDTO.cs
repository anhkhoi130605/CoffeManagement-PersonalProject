using CoffeManagement.Models.Entities.Enum;
using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Inventory
{
	public class ExportInventoryDTO
	{
		[Required(ErrorMessage = "Tên hàng hóa không được để trống")]
		public string? Name { get; set; }
		
		[Required(ErrorMessage = "Ngày xuất là bắt buộc")]
		public DateTime? ExportDate { get; set; }


		[Required(ErrorMessage = "Số lượng không được để trống")]
		public decimal? Quantity { get; set; }


		[Required(ErrorMessage = "Đơn vị không được để trống")]
		//Đơn vị
		public string? Unit { get; set; }
		public InventoryActionEnum Type { get; set; }
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
