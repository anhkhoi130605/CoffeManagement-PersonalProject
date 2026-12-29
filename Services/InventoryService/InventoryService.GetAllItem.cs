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
			var dto = items.Select(x => new InventoryItemDTO
			{
				Name = x.TenThanhPhan,
				ImportDate = x.ChiTietXuatNhapHangs.OrderByDescending(y => y.NgayNhap).FirstOrDefault()?.NgayNhap,
				ExportDate = x.ChiTietXuatNhapHangs.OrderByDescending(y => y.NgayXuat).FirstOrDefault()?.NgayXuat,
				Quantity = x.KhoiLuongTon,
				Unit = x.DonViTinh,
				Price = x.ChiTietXuatNhapHangs.Select(y => y.DonGia).FirstOrDefault(),
				TotalPrice = x.KhoiLuongTon * x.ChiTietXuatNhapHangs.Select(y => y.DonGia).FirstOrDefault()
			}).ToList();
			return dto;
		}
	}
}
