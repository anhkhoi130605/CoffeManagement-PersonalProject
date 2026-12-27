using CoffeManagement.DTOs.Sale;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
	/// Lấy tất cả các món trong menu
	/// </summary>
	public partial class SaleService
	{
		public async Task<List<MenuItemDTO>> GetMenuAsync(CancellationToken cancellationToken = default)
		{
			var items = await _unitOfWork.GenericRepository<ThucDon>().GetAllAsync(cancellationToken);
			return items
				.OrderBy(m => m.SoThuTu ?? int.MaxValue).ThenBy(m => m.TenMon)
				.Select(t => new MenuItemDTO
				{
					DishId = t.MaMon,
					Name = string.IsNullOrWhiteSpace(t.TenMon) ? t.MaMon : t.TenMon,
					OrderNumber = t.SoThuTu,
					UnitPrice = t.GiaTien
				})
				.ToList();
		}
	}
}
