using CoffeManagement.DTOs.Menu;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MenuService
{
	public partial class MenuService
	{
		/// <summary>
		/// Tìm kiếm trong thực đơn theo tên món hoặc mã món (kèm định lượng thành phần)
		/// </summary>
		public async Task<List<SearchMenuDTO>> SearchMenu(string? searchTerm, CancellationToken cancellationToken = default)
		{
			var query = _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking()
				.Include(t => t.DinhLuongs)
					.ThenInclude(dl => dl.MaNguyenLieuNavigation)
				.AsQueryable();

			if (!string.IsNullOrWhiteSpace(searchTerm))
			{
				var trimmedKeyword = searchTerm.Trim();
				query = query.Where(t =>
					t.TenMon.Contains(trimmedKeyword) ||
					t.MaMon.Contains(trimmedKeyword));
			}

			var result = await query.ToListAsync(cancellationToken);
			return result
				.OrderBy(t => t.SoThuTu ?? int.MaxValue)
				.ThenBy(t => t.MaMon.Length)
				.ThenBy(t => t.TenMon, StringComparer.OrdinalIgnoreCase)
				.Select(t => new SearchMenuDTO
				{
					Id = t.MaMon,
					Number = t.SoThuTu,
					Name = string.IsNullOrWhiteSpace(t.TenMon) ? t.MaMon : t.TenMon,
					Price = t.GiaTien,
					Ingredients = t.DinhLuongs
						.OrderBy(dl => dl.MaNguyenLieu, StringComparer.OrdinalIgnoreCase)
						.Select(dl => new MenuIngredientDTO
						{
							IngredientId = dl.MaNguyenLieu,
							IngredientName = dl.MaNguyenLieuNavigation?.TenThanhPhan ?? dl.MaNguyenLieu,
							Quantity = dl.KhoiLuong,
							Unit = string.IsNullOrWhiteSpace(dl.DonViTinh)
								? dl.MaNguyenLieuNavigation?.DonViTinh
								: dl.DonViTinh
						})
						.ToList(),
					RowVersion = t.RowVersion
				})
				.ToList();
		}
	}
}
