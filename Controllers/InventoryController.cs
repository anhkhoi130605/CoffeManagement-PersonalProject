using CoffeManagement.DTOs.Inventory;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Inventory;
using CoffeManagement.Models.Entities.Enum;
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

		/// <summary>
		/// 6.7.2 Hiển thị form nhập hàng hóa vào kho
		/// GET: Inventory/Import
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Import(CancellationToken cancellationToken)
		{
			ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
			return View(new ImportInventoryDTO
			{
				ImportDate = DateTime.Today,
				Quantity = 1,
				Type = InventoryActionEnum.Import
			});
		}

		/// <summary>
		/// 6.7.2 Xử lý nhập hàng hóa vào kho (hỗ trợ kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Inventory/Import
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Import(ImportInventoryDTO importDto, CancellationToken cancellationToken)
		{
			importDto.Type = InventoryActionEnum.Import;

			if (!ModelState.IsValid)
			{
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				return View(importDto);
			}

			try
			{
				var imported = await _inventoryService.ImportInventoryItem(importDto, cancellationToken);
				TempData["SuccessMessage"] = $"Nhập hàng hóa \"{imported.Name}\" (SL: {imported.Quantity:0.##} {imported.Unit}) thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Import));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				return View(importDto);
			}
		}

		/// <summary>
		/// 6.7.3 Hiển thị form xuất hàng hóa khỏi kho
		/// GET: Inventory/Export
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Export(CancellationToken cancellationToken)
		{
			ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
			return View(new ExportInventoryDTO
			{
				ExportDate = DateTime.Today,
				Quantity = 1,
				Type = InventoryActionEnum.Export
			});
		}

		/// <summary>
		/// 6.7.3 Xử lý xuất hàng hóa khỏi kho (kiểm tra tồn kho, RowVersion và chuẩn PRG)
		/// POST: Inventory/Export
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Export(ExportInventoryDTO exportDto, CancellationToken cancellationToken)
		{
			exportDto.Type = InventoryActionEnum.Export;

			if (!ModelState.IsValid)
			{
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				return View(exportDto);
			}

			try
			{
				var exported = await _inventoryService.ExportInventoryItem(exportDto, cancellationToken);
				TempData["SuccessMessage"] = $"Xuất hàng hóa \"{exported.Name}\" (SL: {exported.Quantity:0.##} {exported.Unit}) thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Export));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				return View(exportDto);
			}
		}

		/// <summary>
		/// 6.7.4 Hiển thị form chỉnh sửa hàng hóa
		/// GET: Inventory/Edit?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Edit(string? id, CancellationToken cancellationToken)
		{
			var existingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
			ViewBag.ExistingItems = existingItems;

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View(new UpdateInventoryItemDTO
				{
					ImportDate = DateTime.Today,
					Quantity = 1,
					Type = InventoryActionEnum.Import
				});
			}

			var item = await _inventoryService.GetInventoryItemByIdAsync(id, cancellationToken);
			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Hàng hóa không tồn tại trong kho!";
				return RedirectToAction(nameof(Edit));
			}

			ViewBag.SelectedId = item.Id;
			return View(item);
		}

		/// <summary>
		/// 6.7.4 Xử lý cập nhật thông tin hàng hóa (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Inventory/Edit
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(UpdateInventoryItemDTO updateDto, CancellationToken cancellationToken)
		{
			var targetId = updateDto.Id?.Trim();
			updateDto.Id = targetId;

			if (string.IsNullOrWhiteSpace(targetId))
			{
				ModelState.AddModelError(string.Empty, "Vui lòng chọn hàng hóa cần chỉnh sửa.");
			}

			if (!ModelState.IsValid)
			{
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View(updateDto);
			}

			try
			{
				var updated = await _inventoryService.UpdateInventoryItem(updateDto, cancellationToken);
				TempData["SuccessMessage"] = $"Cập nhật hàng hóa \"{updated.Name}\" thành công!";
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
				ViewBag.ExistingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View(updateDto);
			}
		}

		/// <summary>
		/// 6.7.5 Hiển thị màn hình chọn / xác nhận xóa hàng hóa
		/// GET: Inventory/Delete?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Delete(string? id, CancellationToken cancellationToken)
		{
			var existingItems = await _inventoryService.GetAllInventoryItems(cancellationToken);
			ViewBag.ExistingItems = existingItems;

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View(new DeleteInventoryDTO());
			}

			var item = existingItems.FirstOrDefault(i =>
				string.Equals(i.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Hàng hóa không tồn tại trong kho!";
				return RedirectToAction(nameof(Delete));
			}

			ViewBag.SelectedId = item.Id;
			var model = new DeleteInventoryDTO
			{
				Id = item.Id,
				Name = item.Name,
				ImportDate = item.ImportDate,
				ExportDate = item.ExportDate,
				Quantity = item.Quantity,
				Unit = item.Unit,
				Price = item.Price,
				TotalPrice = item.TotalPrice,
				RowVersion = item.RowVersion
			};

			return View(model);
		}

		/// <summary>
		/// 6.7.5 Xử lý xóa hàng hóa khỏi kho (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Inventory/Delete
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Delete(DeleteInventoryDTO deleteDto, byte[]? rowVersion, CancellationToken cancellationToken)
		{
			var targetId = deleteDto?.Id?.Trim();
			if (string.IsNullOrWhiteSpace(targetId))
			{
				TempData["ErrorMessage"] = "Vui lòng chọn hàng hóa cần xóa.";
				return RedirectToAction(nameof(Delete));
			}

			try
			{
				var deleted = await _inventoryService.DeleteInventoryItem(deleteDto!, rowVersion, cancellationToken);
				TempData["SuccessMessage"] = $"Xóa hàng hóa \"{deleted.Name}\" thành công!";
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
		/// 6.7.6 Tìm kiếm hàng hóa theo tên hoặc mã hàng hóa
		/// GET: Inventory/Search?searchTerm=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Search(string? searchTerm, CancellationToken cancellationToken)
		{
			var keyword = searchTerm?.Trim() ?? string.Empty;
			var allItems = await _inventoryService.GetAllInventoryItems(cancellationToken);

			ViewBag.SearchTerm = keyword;
			ViewBag.HasSearched = !string.IsNullOrWhiteSpace(keyword);
			ViewBag.AllItems = allItems;

			var results = !string.IsNullOrWhiteSpace(keyword)
				? await _inventoryService.SearchInventoryItem(keyword, cancellationToken)
				: allItems;

			return View(results);
		}
	}
}
