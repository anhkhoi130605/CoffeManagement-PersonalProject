using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Models.Entities;
using CoffeManagement.Models.Entities.Enum;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	public partial class InventoryService
	{
		/// <summary>
		/// Lấy chi tiết 1 mặt hàng theo mã nguyên liệu (MaNguyenLieu) để hiển thị lên form chỉnh sửa
		/// </summary>
		public async Task<UpdateInventoryItemDTO?> GetInventoryItemByIdAsync(string id, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return null;
			}

			var targetId = id.Trim();
			var item = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.AsNoTracking()
				.Include(nl => nl.ChiTietXuatNhapHangs)
				.FirstOrDefaultAsync(nl => nl.MaNguyenLieu == targetId, cancellationToken);

			if (item == null)
			{
				return null;
			}

			var latestImport = item.ChiTietXuatNhapHangs
				.Where(ct => ct.Loai == InventoryActionEnum.Import || ct.NgayNhap.HasValue)
				.OrderByDescending(ct => ct.NgayNhap)
				.ThenByDescending(ct => ct.MaXuatNhap)
				.FirstOrDefault();

			var latestPrice = item.ChiTietXuatNhapHangs
				.Where(ct => ct.DonGia.HasValue)
				.OrderByDescending(ct => ct.MaXuatNhap)
				.Select(ct => ct.DonGia)
				.FirstOrDefault();

			var latestExportDate = item.ChiTietXuatNhapHangs
				.OrderByDescending(ct => ct.NgayXuat)
				.FirstOrDefault()?.NgayXuat;

			return new UpdateInventoryItemDTO
			{
				Id = item.MaNguyenLieu,
				Name = item.TenThanhPhan,
				Quantity = item.KhoiLuongTon ?? 0m,
				Unit = item.DonViTinh,
				Price = latestPrice ?? 0m,
				ImportDate = latestImport?.NgayNhap ?? DateTime.Today,
				ExportDate = latestExportDate,
				Type = InventoryActionEnum.Import,
				RowVersion = item.RowVersion
			};
		}
	}
}
