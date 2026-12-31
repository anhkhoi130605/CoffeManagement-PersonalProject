using CoffeManagement.DTOs.Marketing;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Marketing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.9 Quản lý Marketing (UC08 - Chỉ Quản lý).
	/// Chức năng: Xem các chương trình khuyến mãi, thêm, sửa và xóa khuyến mãi.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class MarketingController : Controller
	{
		// TODO: Edit (GET/POST - Sửa khuyến mãi)
		// TODO: Delete (GET/POST - Xóa khuyến mãi)
		private readonly IMarketingService _marketingService;

		public MarketingController(IMarketingService marketingService)
		{
			_marketingService = marketingService;
		}

		/// <summary>
		/// 6.9.1 Xem danh sách chương trình khuyến mãi
		/// GET: Marketing/Index
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(CancellationToken cancellationToken)
		{
			var items = await _marketingService.GetAllItemAsync(cancellationToken);
			return View(items);
		}

		/// <summary>
		/// 6.9.2 Hiển thị form thêm chương trình khuyến mãi
		/// GET: Marketing/Create
		/// </summary>
		[HttpGet]
		public IActionResult Create()
		{
			var today = DateOnly.FromDateTime(DateTime.Today);
			return View(new CreateDiscountDTO
			{
				StartDate = today,
				EndDate = today.AddDays(7),
				DiscountPercentage = 10
			});
		}

		/// <summary>
		/// 6.9.2 Xử lý thêm chương trình khuyến mãi mới
		/// POST: Marketing/Create
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(CreateDiscountDTO discount, CancellationToken cancellationToken)
		{
			if (!ModelState.IsValid)
			{
				return View(discount);
			}

			try
			{
				var created = await _marketingService.CreateDiscountAsync(discount, cancellationToken);
				TempData["SuccessMessage"] = $"Thêm chương trình khuyến mãi \"{created.Name}\" thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is ConcurrencyConflictException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				return View(discount);
			}
		}
	}
}
