using System.Net;
using System.Text;
using IdentityRbacCore.Models;
using IdentityRbacCore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace IdentityRbacCore.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly IWebHostEnvironment _environment;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        IEmailService emailService, IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _environment = environment;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Le password sbagliate contano per il blocco dell'utente (solo per chi ha LockoutEnabled)
        var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return RedirectToLocal(returnUrl);
        }
        if (result.IsLockedOut)
        {
            return View("Lockout");
        }
        ModelState.AddModelError("", "Invalid login attempt.");
        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var user = new ApplicationUser { UserName = model.Email, Email = model.Email, Name = model.Name, SurName = model.SurName };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                string code = Encode(await _userManager.GenerateEmailConfirmationTokenAsync(user));
                string callbackUrl = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, code }, Request.Scheme)!;
                await _emailService.SendAsync(model.Email, "Confirm your account",
                    "Please confirm your account by clicking this link: <a href=\"" + WebUtility.HtmlEncode(callbackUrl) + "\">link</a>");
                ViewData["Link"] = DemoLink(callbackUrl);
                return View("DisplayEmail");
            }
            AddErrors(result);
        }
        return View(model);
    }

    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(int userId, string? code)
    {
        if (userId <= 0 || code == null)
        {
            return View("Error");
        }
        var user = await _userManager.FindByIdAsync(userId.ToString());
        string? token = Decode(code);
        if (user == null || token == null)
        {
            return View("Error");
        }
        var result = await _userManager.ConfirmEmailAsync(user, token);
        return View(result.Succeeded ? "ConfirmEmail" : "Error");
    }

    [AllowAnonymous]
    public IActionResult ForgotPassword(string? email = null)
    {
        return View(new ForgotPasswordViewModel { Email = email ?? "" });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByNameAsync(model.Email);
        if (user == null)
        {
            // Non si rivela che l'utente non esiste
            return View("ForgotPasswordConfirmation");
        }

        if (User.IsInRole(ApplicationGroupManager.AdminRoleName))
        {
            // L'amministratore conosce l'email degli utenti che ha creato: la conferma lui
            if (!user.EmailConfirmed)
            {
                await _userManager.ConfirmEmailAsync(user, await _userManager.GenerateEmailConfirmationTokenAsync(user));
            }
        }
        else if (!await _userManager.IsEmailConfirmedAsync(user))
        {
            // Non si rivela che l'email non e' confermata
            return View("ForgotPasswordConfirmation");
        }

        string code = Encode(await _userManager.GeneratePasswordResetTokenAsync(user));
        string callbackUrl = Url.Action("ResetPassword", "Account", new { code }, Request.Scheme)!;
        await _emailService.SendAsync(model.Email, "Reset Password",
            "Please reset your password by clicking here: <a href=\"" + WebUtility.HtmlEncode(callbackUrl) + "\">link</a>");
        ViewData["Link"] = DemoLink(callbackUrl);
        return View("ForgotPasswordConfirmation");
    }

    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult ResetPassword(string? code = null)
    {
        return code == null ? View("Error") : View(new ResetPasswordViewModel { Code = code });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var user = await _userManager.FindByNameAsync(model.Email);
        if (user == null)
        {
            // Non si rivela che l'utente non esiste
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }
        var result = await _userManager.ResetPasswordAsync(user, Decode(model.Code) ?? "", model.Password);
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }
        AddErrors(result);
        return View(model);
    }

    [AllowAnonymous]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> LogOff()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Il link di conferma o di cambio password va solo nell'email. Mostrarlo nella pagina permetterebbe
    // a chiunque di cambiare la password di un altro utente: lo si fa soltanto in sviluppo, cioe'
    // nell'ambiente Development, senza posta configurata e per le richieste dal computer locale.
    private string? DemoLink(string callbackUrl)
    {
        var remote = HttpContext.Connection.RemoteIpAddress;
        bool local = remote != null && IPAddress.IsLoopback(remote);
        return _environment.IsDevelopment() && !_emailService.IsConfigured && local ? callbackUrl : null;
    }

    // I codici di Identity contengono caratteri non adatti a un indirizzo: si trasportano in Base64 URL
    private static string Encode(string token)
    {
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    private static string? Decode(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }
}
