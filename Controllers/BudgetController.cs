using CoffeManagement.DTOs.Budget;
using CoffeManagement.Interfaces.Budget;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.10 Quản lý ngân sách (UC09 - Chỉ Quản lý).
	/// Chức năng: Xem thu chi theo khoảng thời gian, thêm khoản chi tiêu.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class BudgetController : Controller
	{
		private readonly IBudgetService _budgetService;

		public BudgetController(IBudgetService budgetService)
		{
			_budgetService = budgetService;
		}





		/// <summary>
		/// 6.10.1 Xem thu chi theo khoảng thời gian (Từ ngày - đến ngày)
		/// GET: Budget/Index?startDate=...&endDate=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(DateOnly? startDate, DateOnly? endDate, CancellationToken cancellationToken)
		{
			var today = DateOnly.FromDateTime(DateTime.Today);
			var from = startDate ?? new DateOnly(today.Year, 1, 1);
			var to = endDate ?? today;

			ViewBag.StartDate = from;
			ViewBag.EndDate = to;

			try
			{
				var items = await _budgetService.GetAllBudgetAsync(from, to, cancellationToken);
				return View(items);
			}
			catch (ArgumentException ex)
			{
				ViewBag.ErrorMessage = ex.Message;
				return View(new List<BudgeDTO>());
			}
		}






		/// <summary>
		/// 6.10.2 Hiển thị bảng danh sách chi tiêu kèm dòng thêm mới (&lt;thêm&gt;)
		/// GET: Budget/CreateExpense
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> CreateExpense(CancellationToken cancellationToken)
		{
			var existingExpenses = await _budgetService.GetAllExpensesAsync(cancellationToken);
			return View(existingExpenses);
		}






		/// <summary>
		/// 6.10.2 Lưu các khoản chi tiêu mới nhập (chuẩn PRG)
		/// POST: Budget/CreateExpense
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> CreateExpense(List<ExpenseItemDTO>? newExpenses, CancellationToken cancellationToken)
		{
			try
			{
				var saved = await _budgetService.AddExpensesAsync(
					newExpenses ?? new List<ExpenseItemDTO>(),
					User.Identity?.Name,
					cancellationToken);

				TempData["SuccessMessage"] = $"Đã thêm {saved.Count} khoản chi tiêu thành công!";
				return RedirectToAction(nameof(CreateExpense));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ViewBag.ErrorMessage = ex.Message;
				ViewBag.PendingExpenses = newExpenses ?? new List<ExpenseItemDTO>();
				var existingExpenses = await _budgetService.GetAllExpensesAsync(cancellationToken);
				return View(existingExpenses);
			}
		}

		/// <summary>
		/// 6.10.2 Hiển thị bảng danh sách chi tiêu kèm dòng thêm mới (&lt;thêm&gt;)
		/// GET: Budget/CreateExpense
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> CreateExpense(CancellationToken cancellationToken)
		{
			var existingExpenses = await _budgetService.GetAllExpensesAsync(cancellationToken);
			return View(existingExpenses);
		}

		/// <summary>
		/// 6.10.2 Lưu các khoản chi tiêu mới nhập (chuẩn PRG)
		/// POST: Budget/CreateExpense
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> CreateExpense(List<ExpenseItemDTO>? newExpenses, CancellationToken cancellationToken)
		{
			try
			{
				var saved = await _budgetService.AddExpensesAsync(
					newExpenses ?? new List<ExpenseItemDTO>(),
					User.Identity?.Name,
					cancellationToken);

				TempData["SuccessMessage"] = $"Đã thêm {saved.Count} khoản chi tiêu thành công!";
				return RedirectToAction(nameof(CreateExpense));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ViewBag.ErrorMessage = ex.Message;
				ViewBag.PendingExpenses = newExpenses ?? new List<ExpenseItemDTO>();
				var existingExpenses = await _budgetService.GetAllExpensesAsync(cancellationToken);
				return View(existingExpenses);
			}
		}
	}
}
