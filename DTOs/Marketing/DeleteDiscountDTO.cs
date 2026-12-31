namespace CoffeManagement.DTOs.Marketing
{
	public class DeleteDiscountDTO
	{
		public string? MaKhuyenMai { get; set; }
		public string? TenKhuyenMai { get; set; }
		public DateTime? NgayBatDau { get; set; }
		public DateTime? NgayKetThuc { get; set; }
		public decimal? PhanTramGiamGia { get; set; }
		public byte[]? RowVersion { get; set; }
		public string RowVersionBase64 =>
			RowVersion != null && RowVersion.Length > 0
				? Convert.ToBase64String(RowVersion)
				: string.Empty;
	}
}
