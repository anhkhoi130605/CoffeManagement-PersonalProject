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
		// TODO: Create (GET/POST - Thêm khuyến mãi)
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
	}
}
