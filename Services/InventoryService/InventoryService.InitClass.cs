using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Interfaces.Inventory;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.InventoryService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.7 Quản lý kho hàng (UC06).
	/// Chức năng: Xem danh sách nguyên liệu/hàng hóa, nhập kho, xuất kho (kiểm tra tồn kho), sửa, xóa và tìm kiếm (NguyenLieu, ChiTietXuatNhapHang).
	/// </summary>
	public partial class InventoryService : IInventoryService
	{
		private readonly IUnitOfWork _unitOfWork;
		public InventoryService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
