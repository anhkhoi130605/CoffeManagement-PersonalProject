using CoffeManagement.DTOs.User;
using CoffeManagement.Interfaces.Employees;
using CoffeManagement.Interfaces.Users;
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

		private readonly IEmployeeService _employeeService;
		private readonly IRoleServices _roleServices;
		public EmployeeController(IEmployeeService employeeService, IRoleServices roleServices)
		{
			_employeeService = employeeService;
			_roleServices = roleServices;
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
			var listUser = await _employeeService.GetAllUserProfileAsync(cancellationToken);
			return View(listUser);
		}




		/// <summary>
		/// Xem thông tin thêm nhân viên mới
		/// GET Employee/Create
		/// </summary>
		/// <param name="user"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpGet]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> CreateUserView(CancellationToken cancellationToken)
		{
			ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
			return View(new CreateUserDTO());
		}





		/// <summary>
		/// Thêm mới nhân viên
		/// POST Employee/Create
		/// </summary>
		/// <param name="user"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpPost]
		[ValidateAntiForgeryToken]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> CreateUser(CreateUserDTO user, CancellationToken cancellationToken)
		{
			if (!ModelState.IsValid)
			{
				ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
				return View("CreateUserView", user);
			}
			try
			{
				await _employeeService.AddUser(user, cancellationToken);
				TempData["SuccessMessage"] = "Thêm nhân viên thành công!";
				return RedirectToAction("CreateUserView");
			}
			catch (Exception ex)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
				return View("CreateUserView", user);
			}
		}

		// TODO: Edit (GET/POST - Chỉnh sửa nhân viên)
		// TODO: Delete (GET/POST - Xóa nhân viên)
		// TODO: Search (Tìm kiếm nhân viên)
	}
}
