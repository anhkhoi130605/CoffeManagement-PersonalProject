using CoffeManagement.Interfaces.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.7 Quản lý kho hàng (UC06 - Chỉ Quản lý).
	/// Chức năng: Xem danh sách hàng hóa, nhập hàng, xuất hàng, chỉnh sửa, xóa và tìm kiếm hàng hóa.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class InventoryController : Controller
	{
		// TODO: Import (GET/POST - Nhập hàng hóa)
		// TODO: Export (GET/POST - Xuất hàng hóa)
		// TODO: Edit (GET/POST - Chỉnh sửa hàng hóa)
		// TODO: Delete (Xóa hàng hóa)
		// TODO: Search (Tìm kiếm hàng hóa)
		private readonly IInventoryService _inventoryService;

		public InventoryController(IInventoryService inventoryService)
		{
			_inventoryService = inventoryService;
		}

		/// <summary>
		/// 6.7.1 Xem danh sách hàng hóa trong kho
		/// GET: Inventory/Index
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Index(CancellationToken cancellationToken)
		{
			var items = await _inventoryService.GetAllInventoryItems(cancellationToken);
			return View(items);
		}
	}
}
