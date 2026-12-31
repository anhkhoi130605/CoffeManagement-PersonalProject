using CoffeManagement.DTOs.Report;

namespace CoffeManagement.Interfaces.Reports
{
	/// <summary>
	/// Interface xử lý nghiệp vụ 6.12 Thống kê, báo cáo (Tổng hợp số liệu theo mục và thời gian, xuất file, in báo cáo).
	/// </summary>
	public interface IReportService
	{
		Task<ReportResultDTO> GenerateReportAsync(
			ReportCategory category,
			DateOnly startDate,
			DateOnly endDate,
			string? username = null,
			CancellationToken cancellationToken = default);

		Task<ReportExportFileDTO> ExportReportAsync(
			ReportCategory category,
			DateOnly startDate,
			DateOnly endDate,
			ReportExportFormat format,
			CancellationToken cancellationToken = default);
	}
}
