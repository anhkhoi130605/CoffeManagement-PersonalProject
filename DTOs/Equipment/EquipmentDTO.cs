using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Equipment
{
	public class EquipmentDTO
	{
		public string? Id { get; set; }

		[Required(ErrorMessage = "Vui lòng nhập tên thiết bị.")]
		[StringLength(100, ErrorMessage = "Tên thiết bị không được vượt quá 100 ký tự.")]
		public string? Name { get; set; }

		[Required(ErrorMessage = "Vui lòng chọn ngày mua.")]
		public DateOnly PurchaseDate { get; set; }

		[Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn hoặc bằng 1.")]
		public int Quantity { get; set; } = 1;

		[Range(0, double.MaxValue, ErrorMessage = "Đơn giá không được nhỏ hơn 0.")]
		public decimal UnitPrice { get; set; }

		public decimal TotalPrice { get; set; }

		public byte[]? RowVersion { get; set; }

		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
