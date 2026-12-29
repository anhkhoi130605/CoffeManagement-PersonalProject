using CoffeManagement.Models.Entities.Enum;
using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Inventory
{
	public class UpdateInventoryItemDTO
	{
		public string? Id { get; set; }

		[Required(ErrorMessage = "Tên hàng hóa không được để trống")]
		public string? Name { get; set; }

		[Required(ErrorMessage = "Ngày nhập là bắt buộc")]
		//Ngày nhập
		public DateTime? ImportDate { get; set; }

		public DateTime? ExportDate { get; set; }

		[Required(ErrorMessage = "Số lượng không được để trống")]
		public decimal? Quantity { get; set; }

		[Required(ErrorMessage = "Đơn vị không được để trống")]
		//Đơn vị
		public string? Unit { get; set; }

		[Required(ErrorMessage = "Đơn giá không được để trống")]
		//Đơn giá
		public decimal? Price { get; set; }

		public InventoryActionEnum Type { get; set; }

		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
