using CoffeManagement.Interfaces.Menu;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.MenuService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.8 Quản lý thực đơn (UC07).
	/// Chức năng: Xem, thêm, sửa, xóa, tìm kiếm món ăn/đồ uống kèm định lượng nguyên liệu (ThucDon, DinhLuong).
	/// </summary>
	public partial class MenuService : IMenuService
	{
		private readonly IUnitOfWork _unitOfWork;
		public MenuService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
