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
	}
}
