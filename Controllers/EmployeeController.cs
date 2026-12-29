using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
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
		public async Task<IActionResult> IndexUserView(CancellationToken cancellationToken)
		{
			var username = User.Identity?.Name;
			if (string.IsNullOrEmpty(username))
			{
				return RedirectToAction("Login", "Auth");
			}
			var listUser = await _employeeService.GetAllUserProfileAsync(cancellationToken);
			return View("IndexUserView", listUser);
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
				return RedirectToAction(nameof(IndexUserView));
			}
			catch (Exception ex)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
				return View("CreateUserView", user);
			}
		}







		/// <summary>
		/// Xem form chỉnh sửa nhân viên
		/// GET Employee/Edit?userName=...
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpGet]
		[Authorize]
		public async Task<IActionResult> UpdateUserView(string? userName, CancellationToken cancellationToken)
		{
			ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
			ViewBag.Employees = await _employeeService.GetAllUserProfileAsync(cancellationToken);

			if (string.IsNullOrWhiteSpace(userName))
			{
				return View("UpdateUser",new UpdateUserDTO());
			}

			var user = await _employeeService.GetUserByUserNameAsync(userName, cancellationToken);
			if (user == null)
			{
				TempData["ErrorMessage"] = "Nhân viên không tồn tại!";
				return RedirectToAction(nameof(IndexUserView));
			}

			ViewBag.UserName = userName;
			return View("UpdateUser", user);
		}





		/// <summary>
		/// Cập nhật thông tin nhân viên
		/// POST Employee/Edit
		/// </summary>
		/// <param name="userId"></param>
		/// <param name="user"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpPost]
		[ValidateAntiForgeryToken]
		[Authorize]
		public async Task<IActionResult> UpdateUser([FromQuery] string userName, UpdateUserDTO user, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				ModelState.AddModelError(string.Empty, "Vui lòng chọn nhân viên cần chỉnh sửa.");
			}

			if (!ModelState.IsValid)
			{
				ViewBag.UserName = userName;
				ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
				ViewBag.Employees = await _employeeService.GetAllUserProfileAsync(cancellationToken);
				return View(user);
			}

			try
			{
				await _employeeService.UpdateUser(userName, user, cancellationToken);
				TempData["SuccessMessage"] = "Cập nhật nhân viên thành công!";
				return RedirectToAction(nameof(IndexUserView));
			}
			catch (ConcurrencyConflictException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(UpdateUserView), new { userName });
			}
			catch (Exception ex)
			{
				ModelState.AddModelError(string.Empty, ex.Message);
				ViewBag.UserName = userName;
				ViewBag.Roles = await _roleServices.GetAllRolesAsync(cancellationToken);
				ViewBag.Employees = await _employeeService.GetAllUserProfileAsync(cancellationToken);
				return View("UpdateUser", user);
			}
		}






		/// <summary>
		/// Xem trang chọn / xác nhận xóa nhân viên
		/// GET Employee/Delete?userName=...
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpGet]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> DeleteUserView(string? userName, CancellationToken cancellationToken)
		{
			var employees = await _employeeService.GetAllUserProfileAsync(cancellationToken);
			ViewBag.Employees = employees;

			if (string.IsNullOrWhiteSpace(userName))
			{
				return View("DeleteUserView", new DeleteUserDTO());
			}

			var user = await _employeeService.GetUserByUserNameAsync(userName, cancellationToken);
			if (user == null)
			{
				TempData["ErrorMessage"] ??= "Nhân viên không tồn tại!";
				return RedirectToAction(nameof(DeleteUserView));
			}

			ViewBag.UserName = user.Username;
			var model = new DeleteUserDTO
			{
				FullName = user.FullName,
				Salary = user.Salary,
				Username = user.Username,
				IsActive = user.IsActive ?? Models.Entities.Enum.UserEnum.ISActive.Active,
				RowVersion = user.RowVersion
			};

			return View("DeleteUserView", model);
		}





		/// <summary>
		/// Xác nhận xóa nhân viên
		/// POST Employee/Delete
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpPost]
		[ValidateAntiForgeryToken]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> DeleteConfirmed(string userName, byte[]? rowVersion, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userName))
			{
				TempData["ErrorMessage"] = "Vui lòng chọn nhân viên cần xóa.";
				return RedirectToAction(nameof(DeleteUserView));
			}

			if (string.Equals(userName.Trim(), User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
			{
				TempData["ErrorMessage"] = "Không thể xóa tài khoản đang đăng nhập!";
				return RedirectToAction(nameof(DeleteUserView), new { userName });
			}

			try
			{
				await _employeeService.DeleteUser(userName, rowVersion, cancellationToken);
				TempData["SuccessMessage"] = "Xóa nhân viên thành công!";
				return RedirectToAction(nameof(IndexUserView));
			}
			catch (KeyNotFoundException ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(DeleteUserView));
			}
			catch (Exception ex)
			{
				TempData["ErrorMessage"] = ex.Message;
				return RedirectToAction(nameof(DeleteUserView), new { userName });
			}
		}

		




		/// <summary>
		/// Tìm kiếm nhân viên
		/// </summary>
		/// <param name="userName"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpGet]
		[Authorize(Roles = "Quản lý")]
		public async Task<IActionResult> SearchUserView(string? userName, CancellationToken cancellationToken)
		{
			var employees = await _employeeService.GetAllUserProfileAsync(cancellationToken);
			ViewBag.Employees = employees;

			if (string.IsNullOrWhiteSpace(userName))
			{
				return View("SearchUserView", new UserDTO());
			}

			userName = userName.Trim();
			// employees đã Include sẵn ChucVu nên có đủ Role (TenChucVu) và Salary (Luong)
			var user = employees.FirstOrDefault(x =>
				string.Equals(x.Username, userName, StringComparison.OrdinalIgnoreCase));

			if (user == null)
			{
				TempData["ErrorMessage"] = "Nhân viên không tồn tại!";
				return RedirectToAction(nameof(SearchUserView));
			}

			ViewBag.UserName = user.Username;
			return View("SearchUserView", user); // user đã là UserDTO có đủ FullName, Role, Salary, IsActive...
		}
	}
}
