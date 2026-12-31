using CoffeManagement.DTOs.Report;
using CoffeManagement.Interfaces.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.12 Thống kê, báo cáo (UC11 - Chỉ Quản lý).
	/// Chức năng: Chọn mục và khoảng thời gian thống kê, xem bảng số liệu, xuất file (.txt/.xls/.sql) và in báo cáo.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class ReportController : Controller
	{
		private static readonly HashSet<string> AllowedPaperSizes = new(StringComparer.OrdinalIgnoreCase)
		{
			"A4", "A5", "A3", "K80", "Letter"
		};

		private readonly IReportService _reportService;

		public ReportController(IReportService reportService)
		{
			_reportService = reportService;
		}

		/// <summary>
		/// 6.12 Hiển thị màn hình thống kê, báo cáo theo mục và khoảng thời gian
		/// GET: Report/Index?category=...&startDate=...&endDate=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(
			ReportCategory category = ReportCategory.All,
			DateOnly? startDate = null,
			DateOnly? endDate = null,
			CancellationToken cancellationToken = default)
		{
			var today = DateOnly.FromDateTime(DateTime.Today);
			var from = startDate ?? new DateOnly(today.Year, 1, 1);
			var to = endDate ?? today;

			try
			{
				var model = await _reportService.GenerateReportAsync(
					category,
					from,
					to,
					User.Identity?.Name,
					cancellationToken);

				return View(model);
			}
			catch (ArgumentException ex)
			{
				ViewBag.ErrorMessage = ex.Message;
				return View(new ReportResultDTO
				{
					Category = category,
					StartDate = from,
					EndDate = to
				});
			}
		}

		/// <summary>
		/// 6.12 Xuất báo cáo ra file .txt, .xls hoặc .sql
		/// POST: Report/Export
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Export(
			ReportCategory category,
			DateOnly startDate,
			DateOnly endDate,
			ReportExportFormat format = ReportExportFormat.Xls,
			CancellationToken cancellationToken = default)
		{
			try
			{
				var exportFile = await _reportService.ExportReportAsync(
					category,
					startDate,
					endDate,
					format,
					cancellationToken);

				return File(exportFile.Content, exportFile.ContentType, exportFile.FileName);
			}
			catch (ArgumentException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Index), new
				{
					category,
					startDate = startDate.ToString("yyyy-MM-dd"),
					endDate = endDate.ToString("yyyy-MM-dd")
				});
			}
		}

		/// <summary>
		/// 6.12 Trang xem trước và in báo cáo theo khổ giấy, máy in và số lượng bản in
		/// GET: Report/Print
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Print(
			ReportCategory category = ReportCategory.All,
			DateOnly? startDate = null,
			DateOnly? endDate = null,
			string? paperSize = "A4",
			string? printerName = "Hp Laser",
			int copies = 1,
			CancellationToken cancellationToken = default)
		{
			var today = DateOnly.FromDateTime(DateTime.Today);
			var from = startDate ?? new DateOnly(today.Year, 1, 1);
			var to = endDate ?? today;

			var normalizedPaperSize = !string.IsNullOrWhiteSpace(paperSize) && AllowedPaperSizes.Contains(paperSize.Trim())
				? paperSize.Trim()
				: "A4";
			var normalizedPrinter = string.IsNullOrWhiteSpace(printerName) ? "Hp Laser" : printerName.Trim();
			var normalizedCopies = Math.Clamp(copies, 1, 20);

			try
			{
				var model = await _reportService.GenerateReportAsync(
					category,
					from,
					to,
					User.Identity?.Name,
					cancellationToken);

				model.PrintSettings = new ReportPrintSettingsDTO
				{
					PaperSize = normalizedPaperSize,
					PrinterName = normalizedPrinter,
					Copies = normalizedCopies
				};

				ViewBag.PrintedBy = User.Identity?.Name ?? "Quản lý";
				ViewBag.PrintedAt = DateTime.Now;
				return View(model);
			}
			catch (ArgumentException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Index), new
				{
					category,
					startDate = from.ToString("yyyy-MM-dd"),
					endDate = to.ToString("yyyy-MM-dd")
				});
			}
		}
	}
}
