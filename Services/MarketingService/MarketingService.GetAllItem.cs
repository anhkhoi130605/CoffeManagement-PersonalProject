using CoffeManagement.DTOs.Marketing;
using CoffeManagement.Models.Entities;

namespace CoffeManagement.Services.MarketingService
{
	public partial class MarketingService
	{
		/// <summary>
		/// Tất cả các khuyến mãi
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public async Task<List<MarketingItemDTO>> GetAllItemAsync(CancellationToken cancellationToken = default)
		{
			var items = await _unitOfWork.GenericRepository<Marketing>().GetAllAsync(cancellationToken);
			return items
				.OrderBy(x => x.MaKhuyenMai.Length)
				.ThenBy(x => x.MaKhuyenMai, StringComparer.OrdinalIgnoreCase)
				.Select(x => new MarketingItemDTO
				{
					Name = x.TenKhuyenMai,
					StartDate = x.NgayBatDau,
					EndDate = x.NgayKetThuc,
					Discount = x.GiamGia,
					RowVersion = x.RowVersion
				})
				.ToList();
		}
	}
}
