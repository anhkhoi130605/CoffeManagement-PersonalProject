using CoffeManagement.DTOs.Menu;

namespace CoffeManagement.Interfaces.Menu
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.8 Quản lý thực đơn (Xem, thêm, sửa, xóa, tìm kiếm món và định lượng thành phần).
	/// </summary>
	public interface IMenuService
	{
		Task<List<SearchMenuDTO>> SearchMenu(string? searchTerm, CancellationToken cancellationToken = default);
		Task<SearchMenuDTO?> GetMenuByIdAsync(string id, CancellationToken cancellationToken = default);
		Task<List<MenuIngredientDTO>> GetAllIngredientsAsync(CancellationToken cancellationToken = default);
		Task<SearchMenuDTO> CreateMenuAsync(CreateMenuDTO createDto, CancellationToken cancellationToken = default);
		Task<SearchMenuDTO> UpdateMenuAsync(UpdateMenuDTO updateDto, CancellationToken cancellationToken = default);
		Task<DeleteMenuDTO> DeleteMenuAsync(string id, byte[]? rowVersion = null, CancellationToken cancellationToken = default);
	}
}
