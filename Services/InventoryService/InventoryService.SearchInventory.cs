using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.InventoryService
{
	public partial class InventoryService
	{
		/// <summary>
		/// 6.7.6 Tìm kiếm nguyên liệu/hàng hóa theo tên hoặc mã nguyên liệu/hàng hóa.
		/// </summary>
		/// <param name="searchTerm"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<InventoryItemDTO>> SearchInventoryItem(string searchTerm, CancellationToken cancellationToken = default)
		{
			var query = _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.AsNoTracking()
				.Include(t => t.ChiTietXuatNhapHangs)
				.AsQueryable();

			if (!string.IsNullOrWhiteSpace(searchTerm))
			{
				var trimmedKeyword = searchTerm.Trim();
				query = query.Where(t =>
					t.TenThanhPhan.Contains(trimmedKeyword) ||
					t.MaNguyenLieu.Contains(trimmedKeyword));
			}

			var result = await query.ToListAsync(cancellationToken);

			return result
				.OrderBy(t => t.MaNguyenLieu.Length)
				.ThenBy(t => t.TenThanhPhan, StringComparer.OrdinalIgnoreCase)
				.Select(t =>
				{
					var latestPrice = t.ChiTietXuatNhapHangs
						.Where(x => x.DonGia.HasValue)
						.OrderByDescending(x => x.MaXuatNhap)
						.Select(x => x.DonGia)
						.FirstOrDefault();

					var quantity = t.KhoiLuongTon ?? 0m;

					return new InventoryItemDTO
					{
						Id = t.MaNguyenLieu,
						Name = string.IsNullOrWhiteSpace(t.TenThanhPhan) ? t.MaNguyenLieu : t.TenThanhPhan,
						ImportDate = t.ChiTietXuatNhapHangs.OrderByDescending(x => x.NgayNhap).FirstOrDefault()?.NgayNhap,
						ExportDate = t.ChiTietXuatNhapHangs.OrderByDescending(x => x.NgayXuat).FirstOrDefault()?.NgayXuat,
						Quantity = quantity,
						Unit = t.DonViTinh ?? string.Empty,
						Price = latestPrice,
						TotalPrice = quantity * (latestPrice ?? 0m),
						RowVersion = t.RowVersion
					};
				})
				.ToList();
		}
	}
}
