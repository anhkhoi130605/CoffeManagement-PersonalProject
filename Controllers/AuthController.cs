using CoffeManagement.DTOs.Auth;
using CoffeManagement.Interfaces.Users;
using CoffeManagement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;


//using CoffeManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client.NativeInterop;
using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;
using System.Security.Claims;

namespace CoffeManagement.Controllers
{
	public class AuthController : Controller
	{
		private readonly IUserServices _accountService;
		public AuthController(IUserServices accountService)
		{
			_accountService = accountService;
		}






		/// <summary>
		/// GET Auth/Login
		/// </summary>
		/// <returns></returns>
		[HttpGet]
		public IActionResult Login()
		{
			if (User.Identity?.IsAuthenticated == true)
			{
				
				return RedirectToAction("Index", "Home");
			}
			return View();
		}






		/// <summary>
		/// POST /Auth/Login
		/// </summary>
		/// <param name="request"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		[HttpPost]
		[AllowAnonymous]
		[ValidateAntiForgeryToken] // Chống tấn công CSRF
		public async Task<IActionResult> Login(AccountRequestDTO request, CancellationToken cancellationToken)
		{
			// Kiểm tra Data Annotation ([Required],...) DTO
			if (!ModelState.IsValid)
			{
				return View(request);
			}
			var result = await _accountService.LoginAsync(request, null, cancellationToken);
			if (!result.IsSuccess)
			{
				ModelState.AddModelError(string.Empty, result.Message ?? "Đăng nhập thất bại.");
				return View(request);
			}
			var claims = new List<Claim>
			{
				new Claim(ClaimTypes.Name, result.Username ?? string.Empty),
				new Claim("FullName", result.FullName ?? string.Empty),
				new Claim(ClaimTypes.Role, result.Role ?? string.Empty)

			};
			var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
			await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));
			return RedirectToAction("Index", "Home");
		}





		/// <summary>
		/// Post Auth/Logout
		/// </summary>
		/// <returns></returns>
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Logout()
		{
			await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
			return RedirectToAction("Login", "Auth");
		}
		
	}
}

