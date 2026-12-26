using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacCore.Controllers;

// Gestione degli utenti e dei gruppi a cui appartengono.
[Authorize(Roles = ApplicationGroupManager.AdminRoleName)]
public class UsersAdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationGroupManager _groupManager;
    private readonly IConfiguration _configuration;

    public UsersAdminController(UserManager<ApplicationUser> userManager, ApplicationGroupManager groupManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _groupManager = groupManager;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString, int? page)
    {
        ViewData["IdSortParm"] = string.IsNullOrEmpty(sortOrder) ? "Id_desc" : "";
        ViewData["UserNameSortParm"] = sortOrder == "username" ? "username_desc" : "username";
        ViewData["NameSortParm"] = sortOrder == "name" ? "name_desc" : "name";
        ViewData["SurNameSortParm"] = sortOrder == "surname" ? "surname_desc" : "surname";

        if (searchString != null)
        {
            page = 1;
        }
        else
        {
            searchString = currentFilter;
        }

        IQueryable<ApplicationUser> users = _userManager.Users;
        if (!string.IsNullOrEmpty(searchString))
        {
            users = users.Where(u => u.UserName!.Contains(searchString)
                                     || u.Name!.Contains(searchString)
                                     || u.SurName!.Contains(searchString));
        }
        users = sortOrder switch
        {
            "username_desc" => users.OrderByDescending(u => u.UserName),
            "username" => users.OrderBy(u => u.UserName),
            "name_desc" => users.OrderByDescending(u => u.Name),
            "name" => users.OrderBy(u => u.Name),
            "surname_desc" => users.OrderByDescending(u => u.SurName),
            "surname" => users.OrderBy(u => u.SurName),
            "Id_desc" => users.OrderByDescending(u => u.Id),
            _ => users.OrderBy(u => u.Id)
        };
        return View(await users.ToPagedListAsync(page, _configuration, sortOrder, searchString));
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return NotFound();
        }
        var groups = await _groupManager.GetUserGroupsAsync(id);
        return View(new UserDetailsViewModel { User = user, GroupNames = groups.Select(g => g.Name).ToList() });
    }

    public async Task<IActionResult> Create()
    {
        ViewData["GroupsList"] = await GroupsListAsync(Array.Empty<int>());
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(RegisterViewModel model, int[]? selectedGroups)
    {
        selectedGroups ??= Array.Empty<int>();
        if (ModelState.IsValid)
        {
            var user = new ApplicationUser { UserName = model.Email, Email = model.Email, Name = model.Name, SurName = model.SurName };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _groupManager.SetUserGroupsAsync(user.Id, selectedGroups);
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        ViewData["GroupsList"] = await GroupsListAsync(selectedGroups);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return NotFound();
        }
        var userGroups = await _groupManager.GetUserGroupsAsync(id);
        return View(new EditUserViewModel
        {
            Id = user.Id,
            Email = user.Email ?? "",
            Name = user.Name,
            SurName = user.SurName,
            GroupsList = await GroupsListAsync(userGroups.Select(g => g.Id))
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditUserViewModel model, int[]? selectedGroups)
    {
        selectedGroups ??= Array.Empty<int>();
        var user = await _userManager.FindByIdAsync(model.Id.ToString());
        if (user == null)
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            // Dati e gruppi vengono salvati insieme: se uno dei due viene rifiutato non cambia nulla
            var result = await _groupManager.InTransactionAsync(async () =>
            {
                user.UserName = model.Email;
                user.Email = model.Email;
                user.Name = model.Name;
                user.SurName = model.SurName;
                var updated = await _userManager.UpdateAsync(user);
                return updated.Succeeded ? await _groupManager.SetUserGroupsAsync(user.Id, selectedGroups) : updated;
            });
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        model.GroupsList = await GroupsListAsync(selectedGroups);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return NotFound();
        }
        return View(user);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return NotFound();
        }

        // Un amministratore che cancella il proprio utente resterebbe fuori per sempre
        if (user.Id.ToString() == _userManager.GetUserId(User))
        {
            ModelState.AddModelError("", "You cannot delete your own account.");
            return View(user);
        }

        // Gruppi e privilegi dell'utente spariscono con la cancellazione a cascata nel database
        var result = await _userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(Index));
        }
        AddErrors(result);
        return View(user);
    }

    private async Task<List<SelectListItem>> GroupsListAsync(IEnumerable<int> selected)
    {
        var chosen = selected.ToHashSet();
        var groups = await _groupManager.Groups.OrderBy(g => g.Id).ToListAsync();
        return groups
            .Select(g => new SelectListItem { Text = g.Name, Value = g.Id.ToString(), Selected = chosen.Contains(g.Id) })
            .ToList();
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
    }
}
