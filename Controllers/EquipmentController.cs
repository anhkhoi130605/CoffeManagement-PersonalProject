using CoffeManagement.DTOs.Equipment;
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
		// TODO: Delete (GET/POST - Xóa thiết bị)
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
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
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
				TempData["ErrorMessage"] = "Trang thiết bị không tồn tại!";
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
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Equipments = await _equipmentService.GetAllEquipmentsAsync(cancellationToken);
				ViewBag.SelectedId = targetId ?? string.Empty;
				return View("UpdateEquipmentView", equipment);
			}
		}
	}
}
