using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IdentityRbacCore.Controllers;

// Profilo dell'utente collegato: i suoi gruppi, i suoi privilegi e il cambio password.
[Authorize]
public class ManageController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationGroupManager _groupManager;

    public ManageController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        ApplicationGroupManager groupManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _groupManager = groupManager;
    }

    public async Task<IActionResult> Index(ManageMessageId? message)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }
        ViewData["StatusMessage"] = message switch
        {
            ManageMessageId.ChangePasswordSuccess => "Your password has been changed.",
            ManageMessageId.Error => "An error has occurred.",
            _ => ""
        };
        ViewData["Groups"] = (await _groupManager.GetUserGroupsAsync(user.Id)).Select(g => g.Name).ToList();
        ViewData["Roles"] = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        return View(user);
    }

    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }
        var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
        if (result.Succeeded)
        {
            // Chi cambia la password resta collegato; le sue altre sessioni vengono chiuse
            await _signInManager.RefreshSignInAsync(user);
            return RedirectToAction(nameof(Index), new { Message = ManageMessageId.ChangePasswordSuccess });
        }
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
        return View(model);
    }
}
