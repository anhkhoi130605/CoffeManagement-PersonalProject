using CoffeManagement.Interfaces.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoffeManagement.Controllers;

public class ProfileController : Controller
{
	public readonly IProfileService _profileService;
	public ProfileController(IProfileService profileService)
	{
		_profileService = profileService;
	}

	[HttpGet]
	[Authorize]
	public async Task<IActionResult> Index(CancellationToken cancellationToken)
	{
		var username = User.Identity?.Name;
		if (string.IsNullOrEmpty(username))
		{
			return RedirectToAction("Login", "Auth");
		}

		var profile = await _profileService.GetUserProfileAsync(username, cancellationToken);
		if (profile == null)
		{
			return NotFound();
		}

		return View(profile);
	}
}