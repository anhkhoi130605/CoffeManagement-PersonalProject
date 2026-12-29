using CoffeManagement.DTOs.User;
using CoffeManagement.Exceptions;
using CoffeManagement.Interfaces.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeManagement.Controllers;

public class ProfileController : Controller
{
	public readonly IProfileService _profileService;
	public ProfileController(IProfileService profileService)
	{
		_profileService = profileService;
	}




	/// <summary>
	/// GET Profile/Index
	/// </summary>
	/// <param name="cancellationToken"></param>
	/// <returns></returns>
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





	/// <summary>
	/// GET Profile/UpdateProfile
	/// </summary>
	/// <param name="cancellationToken"></param>
	/// <returns></returns>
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
			Salary = profile.Salary,
			RowVersion = profile.RowVersion
		};

		return View(model);
	}






	/// <summary>
	/// POST Profile/UpdateProfile
	/// </summary>
	/// <param name="updateUserDTO"></param>
	/// <param name="cancellationToken"></param>
	/// <returns></returns>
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
		catch (ConcurrencyConflictException ex)
		{
			TempData["ErrorMessage"] = ex.Message;
			return RedirectToAction(nameof(UpdateProfile));
		}
		catch (InvalidOperationException ex)
		{
			ModelState.AddModelError(string.Empty, ex.Message);
			return View(updateUserDTO);
		}
		catch (KeyNotFoundException ex)
		{
			ModelState.AddModelError(nameof(UpdateUserDTO.Role), ex.Message);
			return View(updateUserDTO);
		}
	}
}