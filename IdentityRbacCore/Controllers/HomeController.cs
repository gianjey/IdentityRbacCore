using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityRbacCore.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [Authorize]
    public IActionResult About()
    {
        ViewData["Message"] = "Your app description page.";
        return View();
    }

    public IActionResult Contact()
    {
        ViewData["Message"] = "Your contact page.";
        return View();
    }

    // Pagina mostrata per 403, 404 e gli altri codici di errore (vedi UseStatusCodePagesWithReExecute).
    // Viene rieseguita con il metodo della richiesta originale, quindi anche per un POST senza token.
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Status(int code)
    {
        return View(code);
    }

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
