using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.InventoryService
{
	/// <summary>
	/// Xem tất cả hàng hóa
	/// </summary>
	public partial class InventoryService
	{
		public async Task<List<InventoryItemDTO>> GetAllInventoryItems(CancellationToken cancellationToken = default)
		{
			var items = await _unitOfWork.GenericRepository<NguyenLieu>().GetAllAsync(cancellationToken, x => x.ChiTietXuatNhapHangs);
			var dto = items.Select(x =>
			{
				var latestPrice = x.ChiTietXuatNhapHangs
					.Where(y => y.DonGia.HasValue)
					.OrderByDescending(y => y.MaXuatNhap)
					.Select(y => y.DonGia)
					.FirstOrDefault();

				return new InventoryItemDTO
				{
					Id = x.MaNguyenLieu,
					Name = x.TenThanhPhan,
					ImportDate = x.ChiTietXuatNhapHangs.OrderByDescending(y => y.NgayNhap).FirstOrDefault()?.NgayNhap,
					ExportDate = x.ChiTietXuatNhapHangs.OrderByDescending(y => y.NgayXuat).FirstOrDefault()?.NgayXuat,
					Quantity = x.KhoiLuongTon,
					Unit = x.DonViTinh,
					Price = latestPrice,
					TotalPrice = (x.KhoiLuongTon ?? 0m) * (latestPrice ?? 0m),
					RowVersion = x.RowVersion
				};
			}).ToList();
			return dto;
		}
	}
}
