using IdentityRbacCore.Data;
using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacCore.Controllers;

// Esempio di controller protetto: ogni azione dichiara il privilegio che serve per eseguirla.
// Con piu' nomi separati da virgola basta averne uno.
[Authorize]
public class ArticoloController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _configuration;

    public ArticoloController(ApplicationDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    [Authorize(Roles = "Admin,Articolo_Read")]
    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString, int? page)
    {
        ViewData["IdSortParm"] = string.IsNullOrEmpty(sortOrder) ? "id_desc" : "";
        ViewData["TitoloSortParm"] = sortOrder == "titolo" ? "titolo_desc" : "titolo";

        if (searchString != null)
        {
            page = 1;
        }
        else
        {
            searchString = currentFilter;
        }

        IQueryable<Articolo> articoli = _db.Articoli;
        if (!string.IsNullOrEmpty(searchString))
        {
            articoli = articoli.Where(a => a.Titolo.Contains(searchString));
        }
        articoli = sortOrder switch
        {
            "id_desc" => articoli.OrderByDescending(a => a.Id),
            "titolo_desc" => articoli.OrderByDescending(a => a.Titolo),
            "titolo" => articoli.OrderBy(a => a.Titolo),
            _ => articoli.OrderBy(a => a.Id)
        };
        return View(await articoli.ToPagedListAsync(page, _configuration, sortOrder, searchString));
    }

    [Authorize(Roles = "Admin,Articolo_Read")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }
        var articolo = await _db.Articoli.FindAsync(id);
        return articolo == null ? NotFound() : View(articolo);
    }

    [Authorize(Roles = "Articolo_Create")]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Articolo_Create")]
    public async Task<IActionResult> Create([Bind("Titolo,Testo")] Articolo articolo)
    {
        if (ModelState.IsValid)
        {
            _db.Articoli.Add(articolo);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(articolo);
    }

    [Authorize(Roles = "Articolo_Edit")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }
        var articolo = await _db.Articoli.FindAsync(id);
        return articolo == null ? NotFound() : View(articolo);
    }

    [HttpPost]
    [Authorize(Roles = "Articolo_Edit")]
    public async Task<IActionResult> Edit([Bind("Id,Titolo,Testo")] Articolo articolo)
    {
        if (!await _db.Articoli.AnyAsync(a => a.Id == articolo.Id))
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            _db.Update(articolo);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(articolo);
    }

    [Authorize(Roles = "Articolo_Delete")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }
        var articolo = await _db.Articoli.FindAsync(id);
        return articolo == null ? NotFound() : View(articolo);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Articolo_Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var articolo = await _db.Articoli.FindAsync(id);
        if (articolo == null)
        {
            return NotFound();
        }
        _db.Articoli.Remove(articolo);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
