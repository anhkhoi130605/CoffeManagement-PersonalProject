using CoffeManagement.DTOs.Equipment;
using CoffeManagement.Interfaces.Equipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.6 Quản lý trang thiết bị (UC05 - Chỉ Quản lý).
	/// Chức năng: Xem danh sách thiết bị, thêm, chỉnh sửa và xóa thiết bị.
	/// </summary>
	[Authorize(Roles = "Quản lý")]
	public class EquipmentController : Controller
	{
		// TODO: Create (GET/POST - Thêm thiết bị)
		// TODO: Edit (GET/POST - Chỉnh sửa thiết bị)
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
	}
}
