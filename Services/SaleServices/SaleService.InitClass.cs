using CoffeManagement.Interfaces.Sales;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.SaleServices
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.5 Quản lý bán hàng (UC04).
	/// Chức năng: Quản lý bàn (xem, chuyển, gộp, tách, hủy, đặt bàn), gọi món, thanh toán hóa đơn và cài đặt in ấn (Ban, DonHang, ChiTietDonHang, ThongTinDatBan, LichSuThaoTacBan, CaiDatInAn).
	/// </summary>
	public partial class SaleService : ISalesService
	{
		private readonly IUnitOfWork _unitOfWork;

		public SaleService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
