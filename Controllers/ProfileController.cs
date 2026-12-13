using CoffeManagement.DTOs.User;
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



	[HttpGet]
	[Authorize]
	public async Task<IActionResult> UpdateProfile(CancellationToken cancellationToken)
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

		var model = new UpdateUserDTO
		{
			FullName = profile.FullName,
			RoleId = profile.RoleId,
			Role = profile.Role,
			Address = profile.Address,
			PhoneNumber = profile.PhoneNumber,
			Salary = profile.Salary
		};

		return View(model);
	}




	[HttpPost]
	[Authorize]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UpdateProfile(UpdateUserDTO updateUserDTO, CancellationToken cancellationToken)
	{
		if (!ModelState.IsValid)
		{
			return View(updateUserDTO); // Trả về form kèm thông báo lỗi validation
		}
		var username = User.Identity?.Name;
		if (string.IsNullOrEmpty(username))
		{
			return RedirectToAction("Login", "Auth");
		}
		try
		{
			var updatedProfile = await _profileService.UpdateUserProfileAsync(username, updateUserDTO, cancellationToken);
			if (updatedProfile == null)
			{
				return NotFound();
			}
			return RedirectToAction("Index");
		}
		catch (KeyNotFoundException ex)
		{
			ModelState.AddModelError(nameof(UpdateUserDTO.Role), ex.Message);
			return View(updateUserDTO);
		}
	}
}