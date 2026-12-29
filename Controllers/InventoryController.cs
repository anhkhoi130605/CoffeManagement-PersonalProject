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
	}
}
