using CoffeManagement.Interfaces.Budget;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.BudgetService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.10 Quản lý ngân sách (UC09).
	/// Chức năng: Truy vấn thu chi theo khoảng thời gian (NganSach, ChiTietThuTien, ChiTietChiTien), thêm khoản chi tiêu.
	/// </summary>
	public partial class BudgetService : IBudgetService
	{
		private readonly IUnitOfWork _unitOfWork;
		public BudgetService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
