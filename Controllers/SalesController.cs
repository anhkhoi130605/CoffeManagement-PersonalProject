using CoffeManagement.DTOs.Sale;
using CoffeManagement.Exceptions;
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
		/// GET Sales/SplitTable?fromTableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> SplitTable(string? fromTableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(fromTableId))
			{
				ViewBag.SelectedFromTable = await _salesService.GetTableByIdAsync(fromTableId, cancellationToken);
			}

			return View(tables);
		}







		/// <summary>
		/// Xử lý tách món từ bàn nguồn sang bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST Sales/SplitTable
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SplitTable(
			string fromTableId,
			string toTableId,
			Dictionary<string, int> itemsToSplit,
			byte[]? fromRowVersion,
			byte[]? toRowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.SplitTableAsync(
					fromTableId,
					toTableId,
					itemsToSplit,
					username,
					fromRowVersion,
					toRowVersion,
					cancellationToken);

				var fromName = result?.FromTable?.Name ?? fromTableId;
				var toName = result?.ToTable?.Name ?? toTableId;
				var totalQty = result?.SplitItems.Sum(i => i.Quantity) ?? 0;

				TempData["SuccessMessage"] = $"Đã tách thành công {totalQty} phần món từ {fromName} sang {toName}.";
				return RedirectToAction(nameof(SplitTable));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(SplitTable));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(SplitTable), new { fromTableId });
			}
		}







		/// <summary>
		/// Tab Gộp bàn
		/// GET Sales/MergeTable?selectedTableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> MergeTable(string? selectedTableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(selectedTableId))
			{
				ViewBag.SelectedTable = await _salesService.GetTableByIdAsync(selectedTableId, cancellationToken);
			}

			return View(tables);
		}







		/// <summary>
		/// Xử lý gộp nhiều bàn nguồn vào một bàn đích (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST Sales/MergeTable
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> MergeTable(
			List<string> fromTableIds,
			string toTableId,
			Dictionary<string, byte[]>? fromRowVersions,
			byte[]? toRowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.MergeTablesAsync(
					fromTableIds,
					toTableId,
					username,
					fromRowVersions,
					toRowVersion,
					cancellationToken);

				var fromNames = result?.FromListTable
					.Where(t => t != null)
					.Select(t => t!.Name ?? t.Id)
					.ToList();

				var fromLabel = fromNames != null && fromNames.Any()
					? string.Join(", ", fromNames)
					: string.Join(", ", fromTableIds ?? new List<string>());
				var toName = result?.ToTable?.Name ?? toTableId;

				TempData["SuccessMessage"] = $"Đã gộp thành công {fromLabel} vào {toName}.";
				return RedirectToAction(nameof(MergeTable));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(MergeTable));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(MergeTable));
			}
		}







		/// <summary>
		/// Tab Hủy bàn
		/// GET Sales/CancelTable?tableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> CancelTable(string? tableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(tableId))
			{
				ViewBag.SelectedTable = await _salesService.GetTableByIdAsync(tableId, cancellationToken);
			}

			return View(tables);
		}







		/// <summary>
		/// Xử lý hủy bàn và toàn bộ đơn chưa thanh toán của bàn (hỗ trợ RowVersion và chuẩn PRG)
		/// POST Sales/CancelTable
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> CancelTable(
			string tableId,
			byte[]? rowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.CancelTableAsync(
					tableId,
					username,
					rowVersion,
					cancellationToken);

				var tableName = result?.Table?.Name ?? tableId;
				var cancelledOrders = result?.CancelledOrderCount ?? 0;
				TempData["SuccessMessage"] = cancelledOrders > 0
					? $"Đã hủy thành công {tableName} ({cancelledOrders} đơn chưa thanh toán)."
					: $"Đã hủy thành công {tableName}.";
				return RedirectToAction(nameof(CancelTable));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(CancelTable));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(CancelTable), new { tableId });
			}
		}







		/// <summary>
		/// Tab Đặt bàn
		/// GET Sales/ReserveTable?tableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> ReserveTable(string? tableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(tableId))
			{
				ViewBag.SelectedTable = await _salesService.GetTableByIdAsync(tableId, cancellationToken);
			}

			return View(tables);
		}







		/// <summary>
		/// Xử lý đặt bàn trước cho khách (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST Sales/ReserveTable
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ReserveTable(
			ReservationDTO request,
			byte[]? rowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.ReserveTableAsync(
					request,
					username,
					rowVersion,
					cancellationToken);

				var tableName = result?.Table?.Name ?? request.TableId;
				var display = result?.Reservation?.DisplayText;
				TempData["SuccessMessage"] = !string.IsNullOrWhiteSpace(display)
					? $"Đã đặt thành công {tableName} ({display})."
					: $"Đã đặt thành công {tableName}.";
				return RedirectToAction(nameof(ReserveTable));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(ReserveTable));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				TempData["ReserveCustomerName"] = request?.CustomerName;
				TempData["ReservePhoneNumber"] = request?.PhoneNumber;
				if (request != null && request.Date != default)
				{
					TempData["ReserveDate"] = request.Date.ToString("yyyy-MM-dd");
					TempData["ReserveTime"] = request.Time.ToString("HH:mm");
				}
				return RedirectToAction(nameof(ReserveTable), new { tableId = request?.TableId });
			}
		}






		/// <summary>
		/// Tab Chọn thực đơn cho bàn
		/// GET Sales/SelectMenu?tableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> SelectMenuView(string? tableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(tableId))
			{
				ViewBag.SelectedTable = await _salesService.GetTableByIdAsync(tableId, cancellationToken);
				ViewBag.MenuItems = await _salesService.GetMenuAsync(cancellationToken);
			}

			return View("SelectMenu", tables);
		}







		/// <summary>
		/// Xử lý gọi món tại bàn (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST Sales/SelectMenu
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SelectMenu(
			string tableId,
			Dictionary<string, int> itemsToOrder,
			byte[]? rowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.OrderMenuAsync(
					tableId,
					itemsToOrder,
					username,
					rowVersion,
					cancellationToken);

				var tableName = result?.Table?.Name ?? tableId;
				var totalQty = result?.OrderedItems.Sum(i => i.Quantity) ?? 0;
				var addedAmount = result?.AddedAmount ?? 0m;

				TempData["SuccessMessage"] = $"Đã gọi thành công {totalQty} phần món cho {tableName} (+{addedAmount:N0} đ).";
				return RedirectToAction(nameof(SelectMenuView));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(SelectMenuView));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(SelectMenuView), new { tableId });
			}
		}






		/// <summary>
		/// Tab Thanh toán hóa đơn bàn
		/// GET Sales/Checkout?tableId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> CheckoutView(string? tableId, CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);

			if (!string.IsNullOrWhiteSpace(tableId))
			{
				ViewBag.SelectedTable = await _salesService.GetTableByIdAsync(tableId, cancellationToken);
				ViewBag.PrintSettings = await _salesService.GetPrintSettingsAsync(User.Identity?.Name, cancellationToken);
			}

			return View("Checkout", tables);
		}







		/// <summary>
		/// Xử lý thanh toán hóa đơn của bàn (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST Sales/Checkout
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Checkout(
			string tableId,
			decimal customerPaid,
			bool setTableAvailable,
			byte[]? rowVersion,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;

				var result = await _salesService.CheckoutAsync(
					tableId,
					customerPaid,
					setTableAvailable,
					username,
					rowVersion,
					cancellationToken);

				var tableName = result?.Table?.Name ?? tableId;
				var totalAmount = result?.TotalAmount ?? 0m;
				var changeAmount = result?.ChangeAmount ?? 0m;

				TempData["SuccessMessage"] = $"Đã thanh toán thành công {tableName} — Tổng: {totalAmount:N0} đ, khách đưa: {customerPaid:N0} đ, thối lại: {changeAmount:N0} đ.";
				return RedirectToAction(nameof(CheckoutView));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(CheckoutView));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				TempData["CheckoutCustomerPaid"] = customerPaid.ToString(System.Globalization.CultureInfo.InvariantCulture);
				TempData["CheckoutSetTableAvailable"] = setTableAvailable ? "true" : "false";
				return RedirectToAction(nameof(CheckoutView), new { tableId });
			}
		}







		/// <summary>
		/// Tab Cài đặt in ấn hóa đơn
		/// GET Sales/PrintSettingsView
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> PrintSettingsView(CancellationToken cancellationToken)
		{
			var tables = await _salesService.GetAllTablesAsync(cancellationToken);
			ViewBag.PrintSettings = await _salesService.GetPrintSettingsAsync(User.Identity?.Name, cancellationToken);

			return View("PrintSettings", tables);
		}







		/// <summary>
		/// Lưu cài đặt in ấn hóa đơn (Khổ giấy, Máy in, Giới hạn in - chuẩn PRG)
		/// POST Sales/PrintSettings
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> PrintSettings(
			PrintSettingsDTO request,
			CancellationToken cancellationToken)
		{
			try
			{
				var username = User.Identity?.Name;
				var saved = await _salesService.SavePrintSettingsAsync(request, username, cancellationToken);

				TempData["SuccessMessage"] = $"Đã lưu cài đặt in ấn (Khổ giấy: {saved.PaperSize}, Máy in: {saved.PrinterName}, Giới hạn in: {saved.PrintLimit}).";
				return RedirectToAction(nameof(PrintSettingsView));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(PrintSettingsView));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				TempData["ErrorMessage"] = ex.Message;
				TempData["PrintPaperSize"] = request?.PaperSize;
				TempData["PrintPrinterName"] = request?.PrinterName;
				if (request != null)
				{
					TempData["PrintLimit"] = request.PrintLimit.ToString();
				}
				return RedirectToAction(nameof(PrintSettingsView));
			}
		}
	}
}
