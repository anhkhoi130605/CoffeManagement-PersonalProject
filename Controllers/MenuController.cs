using CoffeManagement.DTOs.Menu;
using CoffeManagement.Exceptions;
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
		/// 6.8.2 Hiển thị form thêm món mới vào thực đơn
		/// GET: Menu/Create
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Create(CancellationToken cancellationToken)
		{
			ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);
			return View(new CreateMenuDTO());
		}






		/// <summary>
		/// 6.8.2 Xử lý thêm món mới (kèm định lượng nguyên liệu)
		/// POST: Menu/Create
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(CreateMenuDTO createDto, CancellationToken cancellationToken)
		{
			if (!ModelState.IsValid)
			{
				ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);
				return View(createDto);
			}

			try
			{
				var created = await _menuService.CreateMenuAsync(createDto, cancellationToken);
				TempData["SuccessMessage"] = $"Thêm món \"{created.Name}\" ({created.Id}) vào thực đơn thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException || ex is ConcurrencyConflictException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);
				return View(createDto);
			}
		}






		/// <summary>
		/// 6.8.3 Hiển thị form chỉnh sửa món và định lượng thành phần
		/// GET: Menu/Edit?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Edit(string? id, CancellationToken cancellationToken)
		{
			ViewBag.MenuItems = await _menuService.SearchMenu(null, cancellationToken);
			ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View(new UpdateMenuDTO());
			}

			var item = await _menuService.GetMenuByIdAsync(id, cancellationToken);
			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Món không tồn tại trong thực đơn!";
				return RedirectToAction(nameof(Edit));
			}

			ViewBag.SelectedId = item.Id;
			var model = new UpdateMenuDTO
			{
				Id = item.Id,
				Number = item.Number,
				Name = item.Name,
				Price = item.Price,
				Ingredients = item.Ingredients,
				RowVersion = item.RowVersion
			};

			return View(model);
		}






		/// <summary>
		/// 6.8.3 Xử lý cập nhật món (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Menu/Edit
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(UpdateMenuDTO updateDto, CancellationToken cancellationToken)
		{
			var targetId = updateDto.Id?.Trim();
			updateDto.Id = targetId;

			if (string.IsNullOrWhiteSpace(targetId))
			{
				ModelState.AddModelError(string.Empty, "Vui lòng chọn món cần chỉnh sửa.");
			}

			if (!ModelState.IsValid)
			{
				ViewBag.MenuItems = await _menuService.SearchMenu(null, cancellationToken);
				ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View(updateDto);
			}

			try
			{
				var updated = await _menuService.UpdateMenuAsync(updateDto, cancellationToken);
				TempData["SuccessMessage"] = $"Cập nhật món \"{updated.Name}\" thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Edit), new { id = targetId });
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.MenuItems = await _menuService.SearchMenu(null, cancellationToken);
				ViewBag.Ingredients = await _menuService.GetAllIngredientsAsync(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View(updateDto);
			}
		}






		/// <summary>
		/// 6.8.4 Hiển thị màn hình chọn / xác nhận xóa món
		/// GET: Menu/Delete?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Delete(string? id, CancellationToken cancellationToken)
		{
			var menuItems = await _menuService.SearchMenu(null, cancellationToken);
			ViewBag.MenuItems = menuItems;

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View(new DeleteMenuDTO());
			}

			var item = await _menuService.GetMenuByIdAsync(id, cancellationToken);
			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Món không tồn tại trong thực đơn!";
				return RedirectToAction(nameof(Delete));
			}

			ViewBag.SelectedId = item.Id;
			var model = new DeleteMenuDTO
			{
				Id = item.Id,
				Number = item.Number,
				Name = item.Name,
				Price = item.Price,
				Ingredients = item.Ingredients,
				RowVersion = item.RowVersion
			};

			return View(model);
		}






		/// <summary>
		/// 6.8.4 Xác nhận xóa món khỏi thực đơn (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Menu/Delete
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Delete(string? id, byte[]? rowVersion, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				TempData["ErrorMessage"] = "Vui lòng chọn món cần xóa.";
				return RedirectToAction(nameof(Delete));
			}

			var targetId = id.Trim();
			try
			{
				var deleted = await _menuService.DeleteMenuAsync(targetId, rowVersion, cancellationToken);
				TempData["SuccessMessage"] = $"Xóa món \"{deleted.Name}\" thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (KeyNotFoundException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Delete));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is ConcurrencyConflictException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Delete), new { id = targetId });
			}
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
