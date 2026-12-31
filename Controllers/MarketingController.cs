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






		/// <summary>
		/// 6.9.3 Hiển thị form chỉnh sửa chương trình khuyến mãi (chọn theo tên khuyến mãi)
		/// GET: Marketing/Edit?name=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Edit(string? name, CancellationToken cancellationToken)
		{
			ViewBag.Discounts = await _marketingService.GetAllItemAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(name))
			{
				ViewBag.SelectedName = string.Empty;
				return View(new UpdateDiscountDTO());
			}

			var item = await _marketingService.GetDiscountByNameAsync(name, cancellationToken);
			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Chương trình khuyến mãi không tồn tại!";
				return RedirectToAction(nameof(Edit));
			}

			ViewBag.SelectedName = item.TenKhuyenMai;
			return View(item);
		}






		/// <summary>
		/// 6.9.3 Xử lý cập nhật chương trình khuyến mãi (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Marketing/Edit
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(UpdateDiscountDTO discount, string? selectedName, CancellationToken cancellationToken)
		{
			var currentSelection = !string.IsNullOrWhiteSpace(selectedName)
				? selectedName.Trim()
				: discount.TenKhuyenMai?.Trim();

			if (string.IsNullOrWhiteSpace(discount.MaKhuyenMai) && string.IsNullOrWhiteSpace(currentSelection))
			{
				ModelState.AddModelError(string.Empty, "Vui lòng chọn chương trình khuyến mãi cần sửa.");
			}

			if (!ModelState.IsValid)
			{
				ViewBag.Discounts = await _marketingService.GetAllItemAsync(cancellationToken);
				ViewBag.SelectedName = currentSelection ?? string.Empty;
				return View(discount);
			}

			try
			{
				var updated = await _marketingService.UpdateDiscountAsync(discount, cancellationToken);
				TempData["SuccessMessage"] = $"Cập nhật chương trình khuyến mãi \"{updated.TenKhuyenMai}\" thành công!";
				return RedirectToAction(nameof(Index));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(Edit), new { name = currentSelection });
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Discounts = await _marketingService.GetAllItemAsync(cancellationToken);
				ViewBag.SelectedName = currentSelection ?? string.Empty;
				return View(discount);
			}
		}






		/// <summary>
		/// 6.9.4 Hiển thị màn hình chọn / xác nhận xóa chương trình khuyến mãi (chọn theo tên khuyến mãi)
		/// GET: Marketing/Delete?name=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> Delete(string? name, CancellationToken cancellationToken)
		{
			ViewBag.Discounts = await _marketingService.GetAllItemAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(name))
			{
				ViewBag.SelectedName = string.Empty;
				return View(new DeleteDiscountDTO());
			}

			var item = await _marketingService.GetDiscountByNameAsync(name, cancellationToken);
			if (item == null)
			{
				TempData["ErrorMessage"] ??= "Chương trình khuyến mãi không tồn tại!";
				return RedirectToAction(nameof(Delete));
			}

			ViewBag.SelectedName = item.TenKhuyenMai;
			var model = new DeleteDiscountDTO
			{
				MaKhuyenMai = item.MaKhuyenMai,
				TenKhuyenMai = item.TenKhuyenMai,
				NgayBatDau = item.NgayBatDau,
				NgayKetThuc = item.NgayKetThuc,
				PhanTramGiamGia = item.PhanTramGiamGia,
				RowVersion = item.RowVersion
			};

			return View(model);
		}






		/// <summary>
		/// 6.9.4 Xác nhận xóa chương trình khuyến mãi (kiểm soát đồng thời RowVersion và chuẩn PRG)
		/// POST: Marketing/Delete
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Delete(DeleteDiscountDTO discount, byte[]? rowVersion, CancellationToken cancellationToken)
		{
			var targetName = discount?.TenKhuyenMai?.Trim();
			if (string.IsNullOrWhiteSpace(discount?.MaKhuyenMai) && string.IsNullOrWhiteSpace(targetName))
			{
				TempData["ErrorMessage"] = "Vui lòng chọn chương trình khuyến mãi cần xóa.";
				return RedirectToAction(nameof(Delete));
			}

			try
			{
				var deleted = await _marketingService.DeleteDiscountAsync(discount!, rowVersion, cancellationToken);
				TempData["SuccessMessage"] = $"Xóa chương trình khuyến mãi \"{deleted.TenKhuyenMai}\" thành công!";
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
				return RedirectToAction(nameof(Delete), new { name = targetName });
			}
		}
	}
}
