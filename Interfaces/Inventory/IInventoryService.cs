using CoffeManagement.DTOs.Inventory;

namespace CoffeManagement.Interfaces.Inventory
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.7 Quản lý kho hàng (Xem, nhập, xuất, sửa, xóa, tìm kiếm nguyên liệu/hàng hóa).
	/// </summary>
	public interface IInventoryService
	{
		Task<List<InventoryItemDTO>> GetAllInventoryItems(CancellationToken cancellationToken = default);
		Task<UpdateInventoryItemDTO?> GetInventoryItemByIdAsync(string id, CancellationToken cancellationToken = default);
		Task<ImportInventoryDTO> ImportInventoryItem(ImportInventoryDTO importDto, CancellationToken cancellationToken = default);
		Task<ExportInventoryDTO> ExportInventoryItem(ExportInventoryDTO exportDto, CancellationToken cancellationToken = default);
		Task<UpdateInventoryItemDTO> UpdateInventoryItem(UpdateInventoryItemDTO updateDto, CancellationToken cancellationToken = default);
		Task<DeleteInventoryDTO> DeleteInventoryItem(DeleteInventoryDTO deleteDto, byte[]? rowVersion = null,CancellationToken cancellationToken = default);
		Task<List<InventoryItemDTO>> SearchInventoryItem(string searchTerm, CancellationToken cancellationToken = default);
	}
}
