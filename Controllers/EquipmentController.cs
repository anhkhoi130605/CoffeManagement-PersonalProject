using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Equipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.6 Quản lý trang thiết bị (UC05 - Chỉ Quản lý).
	/// Chức năng: Xem danh sách thiết bị, thêm, chỉnh sửa và xóa thiết bị.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class EquipmentController : Controller
	{
		private readonly IEquipmentService _equipmentService;

		public EquipmentController(IEquipmentService equipmentService)
		{
			_equipmentService = equipmentService;
		}






		/// <summary>
		/// Xem danh sách trang thiết bị
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpGet]
		public async Task<IActionResult> IndexViewEquipment(CancellationToken cancellationToken)
		{
			var equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);
			return View(equipments);
		}



		/// <summary>
		/// Tab Thêm 1 thiết bị mới
		/// GET: Equipment/CreateEquipmentView
		/// </summary>
		[HttpGet]
		public IActionResult CreateEquipmentView()
		{
			return View(new EquipmentDTO
			{
				PurchaseDate = DateOnly.FromDateTime(DateTime.Today),
				Quantity = 1
			});
		}





		/// <summary>
		/// Thêm 1 thiết bị mới
		/// POST: Equipment/CreateEquipment
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> CreateEquipment(EquipmentDTO equipment, CancellationToken cancellationToken)
		{
			if (!ModelState.IsValid)
			{
				return View("CreateEquipmentView", equipment);
			}

			try
			{
				await _equipmentService.CreateEquipmentAsync(equipment, cancellationToken);
				TempData["SuccessMessage"] = $"Thêm trang thiết bị \"{equipment.Name?.Trim()}\" thành công!";
				return RedirectToAction(nameof(IndexViewEquipment));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is ConcurrencyConflictException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				return View("CreateEquipmentView", equipment);
			}
		}





		/// <summary>
		/// Tab Chỉnh sửa thông tin thiết bị
		/// GET: Equipment/UpdateEquipmentView?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> UpdateEquipmentView(string? id, CancellationToken cancellationToken)
		{
			ViewBag.Equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View("UpdateEquipmentView", new EquipmentDTO
				{
					PurchaseDate = DateOnly.FromDateTime(DateTime.Today),
					Quantity = 1
				});
			}

			var equipment = await _equipmentService.GetEquipmentByIdAsync(id, cancellationToken);
			if (equipment == null)
			{
				TempData["ErrorMessage"] ??= "Trang thiết bị không tồn tại!";
				return RedirectToAction(nameof(IndexViewEquipment));
			}

			ViewBag.SelectedId = equipment.Id;
			return View("UpdateEquipmentView", equipment);
		}





		/// <summary>
		/// Cập nhật thông tin trang thiết bị
		/// POST: Equipment/UpdateEquipment
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> UpdateEquipment(string? id, EquipmentDTO equipment, CancellationToken cancellationToken)
		{
			var targetId = !string.IsNullOrWhiteSpace(id) ? id.Trim() : equipment.Id?.Trim();
			equipment.Id = targetId;

			if (string.IsNullOrWhiteSpace(targetId))
			{
				ModelState.AddModelError(string.Empty, "Vui lòng chọn trang thiết bị cần chỉnh sửa.");
			}

			if (!ModelState.IsValid)
			{
				ViewBag.Equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View("UpdateEquipmentView", equipment);
			}

			try
			{
				await _equipmentService.UpdateEquipmentAsync(targetId!, equipment, cancellationToken);
				TempData["SuccessMessage"] = $"Cập nhật trang thiết bị \"{equipment.Name?.Trim()}\" thành công!";
				return RedirectToAction(nameof(IndexViewEquipment));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(UpdateEquipmentView), new { id = targetId });
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View("UpdateEquipmentView", equipment);
			}
		}





		/// <summary>
		/// Tab Chọn / Xác nhận xóa trang thiết bị
		/// GET: Equipment/DeleteEquipmentView?id=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> DeleteEquipmentView(string? id, CancellationToken cancellationToken)
		{
			ViewBag.Equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(id))
			{
				ViewBag.SelectedId = string.Empty;
				return View("DeleteEquipmentView", new EquipmentDTO());
			}

			var equipment = await _equipmentService.GetEquipmentByIdAsync(id, cancellationToken);
			if (equipment == null)
			{
				TempData["ErrorMessage"] ??= "Trang thiết bị không tồn tại!";
				return RedirectToAction(nameof(DeleteEquipmentView));
			}

			ViewBag.SelectedId = equipment.Id;
			return View("DeleteEquipmentView", equipment);
		}





		/// <summary>
		/// Xác nhận xóa trang thiết bị (hỗ trợ kiểm soát đồng thời RowVersion)
		/// POST: Equipment/DeleteEquipment
		/// </summary>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteEquipment(string? id, byte[]? rowVersion, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				TempData["ErrorMessage"] = "Vui lòng chọn trang thiết bị cần xóa.";
				return RedirectToAction(nameof(DeleteEquipmentView));
			}

			var targetId = id.Trim();
			try
			{
				var deletedEquipment = await _equipmentService.DeleteEquipmentAsync(targetId, rowVersion, cancellationToken);
				TempData["SuccessMessage"] = $"Xóa trang thiết bị \"{deletedEquipment.Name}\" thành công!";
				return RedirectToAction(nameof(IndexViewEquipment));
			}
			catch (KeyNotFoundException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(DeleteEquipmentView));
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is ConcurrencyConflictException)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(DeleteEquipmentView), new { id = targetId });
			}
		}





		/// <summary>
		/// Tìm kiếm trang thiết bị theo từ khóa (mã/tên) và khoảng ngày mua
		/// GET: Equipment/SearchEquipmentView?keyword=...&fromDate=...&toDate=...&selectedId=...
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> SearchEquipmentView(
			string? keyword,
			DateOnly? fromDate,
			DateOnly? toDate,
			string? selectedId,
			CancellationToken cancellationToken)
		{
			var allEquipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);
			ViewBag.AllEquipments = allEquipments;
			ViewBag.Keyword = keyword?.Trim() ?? string.Empty;
			ViewBag.FromDate = fromDate;
			ViewBag.ToDate = toDate;

			var hasSearched = !string.IsNullOrWhiteSpace(keyword) || fromDate.HasValue || toDate.HasValue;
			ViewBag.HasSearched = hasSearched;

			List<EquipmentDTO> results;
			try
			{
				results = hasSearched
					? await _equipmentService.SearchEquipmentsAsync(keyword, fromDate, toDate, cancellationToken)
					: allEquipments;
			}
			catch (ArgumentException ex)
			{
				ViewBag.ErrorMessage = ex.Message;
				results = new List<EquipmentDTO>();
			}

			EquipmentDTO? selectedEquipment = null;
			if (!string.IsNullOrWhiteSpace(selectedId))
			{
				var targetId = selectedId.Trim();
				selectedEquipment = results.FirstOrDefault(e =>
					string.Equals(e.Id, targetId, StringComparison.OrdinalIgnoreCase))
					?? await _equipmentService.GetEquipmentByIdAsync(targetId, cancellationToken);
			}
			else if (hasSearched && results.Count == 1)
			{
				selectedEquipment = results[0];
			}

			ViewBag.SelectedEquipment = selectedEquipment;
			ViewBag.SelectedId = selectedEquipment?.Id ?? string.Empty;

			return View("SearchEquipmentView", results);
		}
	}
}
