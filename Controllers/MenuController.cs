using CoffeManagement.Interfaces.Menu;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.8 Quản lý thực đơn (UC07 - Chỉ Quản lý).
	/// Chức năng: Xem danh sách thực đơn, thêm món (kèm thành phần/định lượng), chỉnh sửa, xóa và tìm kiếm món.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class MenuController : Controller
	{
		// TODO: Create (GET/POST - Thêm món và định lượng thành phần)
		// TODO: Edit (GET/POST - Chỉnh sửa món)
		// TODO: Delete (GET/POST - Xóa món)
		private readonly IMenuService _menuService;

		public MenuController(IMenuService menuService)
		{
			_menuService = menuService;
		}

		/// <summary>
		/// 6.8.1 Xem danh sách thực đơn
		/// GET: Menu/Index
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(CancellationToken cancellationToken)
		{
			var items = await _menuService.SearchMenu(null, cancellationToken);
			return View(items);
		}

		/// <summary>
		/// 6.8.5 Tìm kiếm danh mục thực đơn theo tên hoặc mã món
		/// GET: Menu/Search?searchTerm=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Search(string? searchTerm, CancellationToken cancellationToken)
		{
			var keyword = searchTerm?.Trim() ?? string.Empty;
			var allItems = await _menuService.SearchMenu(null, cancellationToken);

			ViewBag.SearchTerm = keyword;
			ViewBag.HasSearched = !string.IsNullOrWhiteSpace(keyword);
			ViewBag.AllItems = allItems;

			var results = !string.IsNullOrWhiteSpace(keyword)
				? await _menuService.SearchMenu(keyword, cancellationToken)
				: allItems;

			return View(results);
		}
	}
}
