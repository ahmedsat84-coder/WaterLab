using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Web.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<string> _passwordHasher;

    public AccountController(AppDbContext context, IPasswordHasher<string> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        string username,
        string password,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ViewData["ErrorMessage"] = "Please enter both username and password.";
            return View();
        }

        var normalized = username.Trim().ToLowerInvariant();
        var credential = await _context.StaffCredentials
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Username == normalized, cancellationToken);

        if (credential is null)
        {
            ViewData["ErrorMessage"] = "Account not found.";
            return View();
        }

        if (!credential.IsActive)
        {
            ViewData["ErrorMessage"] = "Account is deactivated. Contact the Lab Manager.";
            return View();
        }

        var verification = _passwordHasher.VerifyHashedPassword(normalized, credential.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            ViewData["ErrorMessage"] = "Invalid credentials.";
            return View();
        }

        var person = await _context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == credential.PersonId, cancellationToken);

        if (person is null)
        {
            ViewData["ErrorMessage"] = "Staff profile not found.";
            return View();
        }

        var role = ResolveRole(person);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, person.Id.ToString()),
            new(ClaimTypes.Name, person.FullName),
            new("Username", credential.Username),
            new(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal);

        TempData["StatusMessage"] = $"Signed in as {person.FullName} ({role}).";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private static string ResolveRole(Person person) => person switch
    {
        LabManager => "LabManager",
        Receptionist => "Receptionist",
        FieldEngineer => "FieldEngineer",
        LabAnalyst => "LabAnalyst",
        _ => "LabAnalyst"
    };
}