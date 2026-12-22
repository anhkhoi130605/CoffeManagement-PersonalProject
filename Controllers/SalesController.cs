using CoffeManagement.Interfaces.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.5 Quản lý bán hàng (UC04 - Quản lý và Nhân viên).
	/// Chức năng: Xem danh sách bàn, xem bàn, chuyển/gộp/tách/hủy/đặt bàn, chọn thực đơn, thanh toán, cài đặt in ấn.
	/// </summary>
	[Authorize]
	public class SalesController : Controller
	{
		private readonly ISalesService _salesService;

		public SalesController(ISalesService salesService)
		{
			_salesService = salesService;
		}







		/// <summary>
		/// Xem danh sách bàn
		/// GET Sales/Index
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(tables);
		}







		/// <summary>
		/// Xem chi tiết thông tin bàn (các món đã gọi và thông tin đặt trước)
		/// GET Sales/TableDetail?tableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> TableDetail(string tableId, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(tableId))
			{
				return RedirectToAction(nameof(Index));
			}

			var table = await _salesService.GetTableByIdAsync(tableId, cancellationToken);
			if (table == null)
			{
				return RedirectToAction(nameof(Index));
			}

			ViewBag.AllTables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(table);
		}

		/// <summary>
		/// Tab Chuyển bàn
		/// GET Sales/TransferTable?fromTableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> TransferTable(string? fromTableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(fromTableId))
			{
				ViewBag.SelectedFromTable = await _salesService.GetTableByIdAsync(fromTableId, cancellationToken);
			}

			return View(tables);
		}

		/// <summary>
		/// Xử lý chuyển bàn (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG chống gửi trùng)
		/// POST Sales/TransferTable
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> TransferTable(
			string fromTableId,
			string toTableId,
			byte[]? fromRowVersion,
			byte[]? toRowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.TransferTableAsync(
					fromTableId,
					toTableId,
					username,
					fromRowVersion,
					toRowVersion,
					cancellationToken);

				var fromName = result?.FromTable?.Name ?? fromTableId;
				var toName = result?.ToTable?.Name ?? toTableId;
				TempData["SuccessMessage"] = $"Đã chuyển thành công từ {fromName} sang {toName}.";
				return RedirectToAction(nameof(TransferTable));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(TransferTable));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(TransferTable), new { fromTableId });
			}
		}

		/// <summary>
		/// Tab Tách bàn
		/// GET Sales/SplitTable
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> SplitTable(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(tables);
		}

		/// <summary>
		/// Tab Gộp bàn
		/// GET Sales/MergeTable
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> MergeTable(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(tables);
		}

		/// <summary>
		/// Tab Hủy bàn
		/// GET Sales/CancelTable
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> CancelTable(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(tables);
		}

		/// <summary>
		/// Tab Đặt bàn
		/// GET Sales/ReserveTable
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> ReserveTable(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			return View(tables);
		}

		// TODO: SelectMenu (GET/POST - Chọn thực đơn cho bàn)
		// TODO: Checkout (GET/POST - Thanh toán và in hóa đơn)
		// TODO: PrintSettings (GET/POST - Cài đặt máy in, khổ giấy, giới hạn in)
	}
}
