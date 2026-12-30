using CoffeManagement.DTOs.Menu;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MenuService
{
	public partial class MenuService
	{
		/// <summary>
		/// Lấy chi tiết 1 món trong thực đơn kèm định lượng nguyên liệu
		/// </summary>
		public async Task<SearchMenuDTO?> GetMenuByIdAsync(string id, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return null;
			}

			var targetId = id.Trim();
			var item = await _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking()
				.Include(t => t.DinhLuongs)
					.ThenInclude(dl => dl.MaNguyenLieuNavigation)
				.FirstOrDefaultAsync(t => t.MaMon == targetId, cancellationToken);

			if (item == null)
			{
				return null;
			}

			return new SearchMenuDTO
			{
				Id = item.MaMon,
				Number = item.SoThuTu,
				Name = string.IsNullOrWhiteSpace(item.TenMon) ? item.MaMon : item.TenMon,
				Price = item.GiaTien,
				Ingredients = item.DinhLuongs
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
				RowVersion = item.RowVersion
			};
		}

		/// <summary>
		/// Lấy danh sách nguyên liệu hiện có trong kho để chọn làm định lượng món
		/// </summary>
		public async Task<List<MenuIngredientDTO>> GetAllIngredientsAsync(CancellationToken cancellationToken = default)
		{
			var ingredients = await _unitOfWork.GenericRepository<NguyenLieu>()
				.Query()
				.AsNoTracking()
				.ToListAsync(cancellationToken);

			return ingredients
				.OrderBy(nl => nl.MaNguyenLieu.Length)
				.ThenBy(nl => nl.TenThanhPhan, StringComparer.OrdinalIgnoreCase)
				.Select(nl => new MenuIngredientDTO
				{
					IngredientId = nl.MaNguyenLieu,
					IngredientName = nl.TenThanhPhan,
					Unit = nl.DonViTinh
				})
				.ToList();
		}
	}
}
