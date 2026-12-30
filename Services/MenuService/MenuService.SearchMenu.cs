using CoffeManagement.DTOs.Menu;
using CoffeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Services.MenuService
{
	public partial class MenuService
	{
		/// <summary>
		/// Tìm kiếm trong thực đơn
		/// </summary>
		/// <param name="searchTerm"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<SearchMenuDTO>> SearchMenu(string? searchTerm, CancellationToken cancellationToken = default)
		{
			var query = _unitOfWork.GenericRepository<ThucDon>()
				.Query()
				.AsNoTracking();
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
				.Select(t =>
				{
					return new SearchMenuDTO
					{
						Id = t.MaMon,
						Number = t.SoThuTu,
						Name = string.IsNullOrWhiteSpace(t.TenMon) ? t.MaMon : t.TenMon,
						Price = t.GiaTien,
					};
				})
				.ToList();
		}
	}
}
