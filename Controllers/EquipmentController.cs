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
	}
}
