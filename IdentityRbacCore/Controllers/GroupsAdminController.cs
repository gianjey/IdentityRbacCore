using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacCore.Controllers;

// Gestione dei gruppi (i ruoli) e dei privilegi che ogni gruppo concede.
[Authorize(Roles = ApplicationGroupManager.AdminRoleName)]
public class GroupsAdminController : Controller
{
    private readonly ApplicationGroupManager _groupManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IConfiguration _configuration;

    public GroupsAdminController(ApplicationGroupManager groupManager, RoleManager<ApplicationRole> roleManager,
        IConfiguration configuration)
    {
        _groupManager = groupManager;
        _roleManager = roleManager;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString, int? page)
    {
        ViewData["IdSortParm"] = string.IsNullOrEmpty(sortOrder) ? "Id_desc" : "";
        ViewData["NameSortParm"] = sortOrder == "name" ? "name_desc" : "name";
        ViewData["DescriptionSortParm"] = sortOrder == "description" ? "description_desc" : "description";

        if (searchString != null)
        {
            page = 1;
        }
        else
        {
            searchString = currentFilter;
        }

        IQueryable<ApplicationGroup> groups = _groupManager.Groups;
        if (!string.IsNullOrEmpty(searchString))
        {
            groups = groups.Where(g => g.Name.Contains(searchString) || g.Description!.Contains(searchString));
        }
        groups = sortOrder switch
        {
            "name_desc" => groups.OrderByDescending(g => g.Name),
            "name" => groups.OrderBy(g => g.Name),
            "description_desc" => groups.OrderByDescending(g => g.Description),
            "description" => groups.OrderBy(g => g.Description),
            "Id_desc" => groups.OrderByDescending(g => g.Id),
            _ => groups.OrderBy(g => g.Id)
        };
        return View(await groups.ToPagedListAsync(page, _configuration, sortOrder, searchString));
    }

    public async Task<IActionResult> Details(int id)
    {
        var group = await _groupManager.FindByIdAsync(id);
        if (group == null)
        {
            return NotFound();
        }
        var roles = await _groupManager.GetGroupRolesAsync(id);
        return View(new GroupDetailsViewModel { Group = group, RoleNames = roles.Select(r => r.Name!).ToList() });
    }

    public async Task<IActionResult> Create()
    {
        return View(await WithRolesAsync(new GroupViewModel(), Array.Empty<string>()));
    }

    [HttpPost]
    public async Task<IActionResult> Create(GroupViewModel model, string[]? selectedRoles)
    {
        selectedRoles ??= Array.Empty<string>();
        if (ModelState.IsValid)
        {
            var result = await _groupManager.CreateGroupAsync(model.Name, model.Description, selectedRoles);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View(await WithRolesAsync(model, selectedRoles));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var group = await _groupManager.FindByIdAsync(id);
        if (group == null)
        {
            return NotFound();
        }
        var groupRoles = await _groupManager.GetGroupRolesAsync(id);
        var model = new GroupViewModel { Id = group.Id, Name = group.Name, Description = group.Description };
        return View(await WithRolesAsync(model, groupRoles.Select(r => r.Name!)));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(GroupViewModel model, string[]? selectedRoles)
    {
        selectedRoles ??= Array.Empty<string>();
        if (await _groupManager.FindByIdAsync(model.Id) == null)
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            var result = await _groupManager.UpdateGroupAsync(model.Id, model.Name, model.Description, selectedRoles);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View(await WithRolesAsync(model, selectedRoles));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var group = await _groupManager.FindByIdAsync(id);
        if (group == null)
        {
            return NotFound();
        }
        return View(group);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var group = await _groupManager.FindByIdAsync(id);
        if (group == null)
        {
            return NotFound();
        }
        var result = await _groupManager.DeleteGroupAsync(id);
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(Index));
        }
        AddErrors(result);
        return View(await _groupManager.FindByIdAsync(id));
    }

    // Riempie l'elenco dei privilegi tra cui scegliere, segnando quelli selezionati
    private async Task<GroupViewModel> WithRolesAsync(GroupViewModel model, IEnumerable<string> selected)
    {
        var chosen = selected.ToHashSet();
        var roles = await _roleManager.Roles.OrderBy(r => r.Id).ToListAsync();
        model.RolesList = roles
            .Select(r => new SelectListItem { Text = r.Name, Value = r.Id.ToString(), Selected = chosen.Contains(r.Name!) })
            .ToList();
        return model;
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
    }
}
