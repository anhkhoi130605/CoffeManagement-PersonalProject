using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers
{
	[Authorize]
	public class HomeController : Controller
	{
		public IActionResult Index()
		{
			var username = User.FindFirstValue(ClaimTypes.Name);
			var fullName = User.FindFirstValue("FullName");
			var role = User.FindFirstValue(ClaimTypes.Role);

			Console.WriteLine($"[Home/Index] Username: {username} | FullName: {fullName} | Role: {role}");
			return View();
		}
	}
}
