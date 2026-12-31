using CoffeManagement.DTOs.Marketing;

namespace CoffeManagement.Interfaces.Marketing
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.9 Quản lý Marketing (Xem, thêm, sửa, xóa chương trình khuyến mãi).
	/// </summary>
	public interface IMarketingService
	{
		Task<List<MarketingItemDTO>> GetAllItemAsync(CancellationToken cancellationToken = default);
		Task<UpdateDiscountDTO?> GetDiscountByNameAsync(string name, CancellationToken cancellationToken = default);
		Task<CreateDiscountDTO> CreateDiscountAsync(CreateDiscountDTO discount, CancellationToken cancellationToken = default);
		Task<UpdateDiscountDTO> UpdateDiscountAsync(UpdateDiscountDTO discount, CancellationToken cancellationToken = default);
		Task<DeleteDiscountDTO> DeleteDiscountAsync(DeleteDiscountDTO discount, byte[]? rowVersion = null, CancellationToken cancellationToken = default);
	}
}
