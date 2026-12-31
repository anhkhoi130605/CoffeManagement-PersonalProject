using CoffeManagement.Interfaces.Reports;
using CoffeManagement.Models.Transactions.Interfaces;

namespace CoffeManagement.Services.ReportService
{
	/// <summary>
	/// Service xử lý nghiệp vụ 6.12 Thống kê, báo cáo (UC11).
	/// Chức năng: Tổng hợp số liệu theo 8 mục thống kê, xuất file (.txt, .xls, .sql) và hỗ trợ cấu hình in báo cáo.
	/// </summary>
	public partial class ReportService : IReportService
	{
		private readonly IUnitOfWork _unitOfWork;

		public ReportService(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
	}
}
