using CoffeManagement.DTOs.Sale;

namespace CoffeManagement.Interfaces.Sales
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.5 Quản lý bán hàng (Quản lý bàn, đặt bàn, gọi món, thanh toán, cài đặt in ấn).
	/// </summary>
	public interface ISalesService
	{
		Task<List<TableDTO>> GetAllTablesAsync(CancellationToken cancellationToken = default);
		Task<TableDTO?> GetTableByIdAsync(string tableId, CancellationToken cancellationToken = default);
		Task<TransferTableDTO?> TransferTableAsync(
			string fromTableId,
			string toTableId,
			string? username = null,
			byte[]? fromRowVersion = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default);
		Task<MergeTableDTO?> MergeTablesAsync(
			List<string> fromTableIds,
			string toTableId,
			string? username = null,
			Dictionary<string, byte[]>? fromRowVersions = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default);
		Task<SplitTableDTO?> SplitTableAsync(
			string fromTableId,
			string toTableId,
			Dictionary<string, int> itemsToSplit,
			string? username = null,
			byte[]? fromRowVersion = null,
			byte[]? toRowVersion = null,
			CancellationToken cancellationToken = default);
		Task<CancelTableDTO?> CancelTableAsync(
			string tableId,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default);
		Task<ReserveTableDTO?> ReserveTableAsync(
			ReservationDTO request,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default);
		Task<List<MenuItemDTO>> GetMenuAsync(CancellationToken cancellationToken = default);
		Task<OrderMenuDTO?> OrderMenuAsync(
			string tableId,
			Dictionary<string, int> itemsToOrder,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default);
		Task<CheckoutDTO?> CheckoutAsync(
			string tableId,
			decimal customerPaid,
			bool setTableAvailable = false,
			string? username = null,
			byte[]? rowVersion = null,
			CancellationToken cancellationToken = default);
		Task<PrintSettingsDTO?> GetPrintSettingsAsync(
			string? username = null,
			CancellationToken cancellationToken = default);
		Task<PrintSettingsDTO> SavePrintSettingsAsync(
			PrintSettingsDTO request,
			string? username = null,
			CancellationToken cancellationToken = default);
	}

}