using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IdentityRbacCore.Controllers;

// Gestione dei privilegi (i "role" di Identity).
[Authorize(Roles = ApplicationGroupManager.AdminRoleName)]
public class RolesAdminController : Controller
{
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;

    public RolesAdminController(RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString, int? page)
    {
        ViewData["IdSortParm"] = string.IsNullOrEmpty(sortOrder) ? "Id_desc" : "";
        ViewData["NameSortParm"] = sortOrder == "name" ? "name_desc" : "name";

        if (searchString != null)
        {
            page = 1;
        }
        else
        {
            searchString = currentFilter;
        }

        IQueryable<ApplicationRole> roles = _roleManager.Roles;
        if (!string.IsNullOrEmpty(searchString))
        {
            roles = roles.Where(r => r.Name!.Contains(searchString));
        }
        roles = sortOrder switch
        {
            "name_desc" => roles.OrderByDescending(r => r.Name),
            "name" => roles.OrderBy(r => r.Name),
            "Id_desc" => roles.OrderByDescending(r => r.Id),
            _ => roles.OrderBy(r => r.Id)
        };
        return View(await roles.ToPagedListAsync(page, _configuration, sortOrder, searchString));
    }

    public async Task<IActionResult> Details(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return NotFound();
        }
        var users = await _userManager.GetUsersInRoleAsync(role.Name!);
        return View(new RoleDetailsViewModel { Role = role, Users = users.OrderBy(u => u.Id).ToList() });
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(RoleViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _roleManager.CreateAsync(new ApplicationRole(model.Name.Trim()));
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return NotFound();
        }
        return View(new RoleViewModel { Id = role.Id, Name = role.Name! });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(RoleViewModel model)
    {
        var role = await _roleManager.FindByIdAsync(model.Id.ToString());
        if (role == null)
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            string newName = model.Name.Trim();
            if (role.Name == ApplicationGroupManager.AdminRoleName && newName != ApplicationGroupManager.AdminRoleName)
            {
                ModelState.AddModelError("", "The " + ApplicationGroupManager.AdminRoleName + " role cannot be renamed.");
                return View(model);
            }
            role.Name = newName;
            var result = await _roleManager.UpdateAsync(role);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return NotFound();
        }
        return View(role);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return NotFound();
        }
        if (role.Name == ApplicationGroupManager.AdminRoleName)
        {
            ModelState.AddModelError("", "The " + ApplicationGroupManager.AdminRoleName + " role cannot be deleted.");
            return View(role);
        }

        // Gruppi e utenti perdono il privilegio con la cancellazione a cascata nel database
        var result = await _roleManager.DeleteAsync(role);
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(Index));
        }
        AddErrors(result);
        return View(role);
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
    }
}
