using CoffeManagement.Interfaces.Employees;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	/// <summary>
	/// 6.4 Quản lý nhân viên (UC03 - Chỉ Quản lý).
	/// Chức năng: Xem danh sách, thêm, chỉnh sửa, xóa và tìm kiếm nhân viên.
	/// </summary>
	
	public class EmployeeController : Controller
	{

		private readonly IEmployeeService _profileService;
		public EmployeeController(IEmployeeService profileService)
		{
			_profileService = profileService;
		}



		/// <summary>
		/// Xem danh sách nhân viên
		/// GET Employee/Index
		/// </summary>
		[HttpGet]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> Index(CancellationToken cancellationToken)
		{
			var username = User.Identity?.Name;
			if (string.IsNullOrEmpty(username))
			{
				return RedirectToAction("Login", "Auth");
			}
			var listUser = await _profileService.GetAllUserProfileAsync(cancellationToken);
			return View(listUser);
		}
		// TODO: Create (GET/POST - Thêm nhân viên)
		// TODO: Edit (GET/POST - Chỉnh sửa nhân viên)
		// TODO: Delete (GET/POST - Xóa nhân viên)
		// TODO: Search (Tìm kiếm nhân viên)
	}
}
