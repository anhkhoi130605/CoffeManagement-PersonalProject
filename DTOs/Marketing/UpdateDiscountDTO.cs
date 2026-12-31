using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.DTOs.Marketing
{
	public class UpdateDiscountDTO
	{
		public string? MaKhuyenMai { get; set; }
		public string? TenKhuyenMai { get; set; }
		public DateTime? NgayBatDau { get; set; }
		public DateTime? NgayKetThuc { get; set; }
		[Range(0, 100, ErrorMessage = "Phần trăm giảm giá phải nằm trong khoảng từ 0 đến 100.")]
		public decimal? PhanTramGiamGia { get; set; }

		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
