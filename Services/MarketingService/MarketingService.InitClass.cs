using CoffeManagement.Interfaces.Marketing;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.MarketingService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.9 Quản lý Marketing (UC08).
	/// Chức năng: Xem, thêm, sửa, xóa chương trình khuyến mãi và kiểm tra ngày bắt đầu/kết thúc, % giảm giá (Marketing, ChiTietKhuyenMai).
	/// </summary>
	public partial class MarketingService : IMarketingService
	{
		private readonly IUnitOfWork _unitOfWork;

		public MarketingService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
