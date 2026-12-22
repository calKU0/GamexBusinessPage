using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GamexBusinessPage.Services.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GamexBusinessPage.Pages.Admin;

public class LoginModel : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly LoginLimiter _limiter;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(IConfiguration configuration, LoginLimiter limiter, ILogger<LoginModel> logger)
    {
        _configuration = configuration;
        _limiter = limiter;
        _logger = logger;
    }

    [BindProperty]
    [Required(ErrorMessage = "Podaj hasło administratora.")]
    public string Password { get; set; } = string.Empty;

    public void OnGet()
    {
        ViewData["Title"] = "Panel administracyjny - logowanie";
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ViewData["Title"] = "Panel administracyjny - logowanie";

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_limiter.TryAttempt(HttpContext.Connection.RemoteIpAddress))
        {
            _logger.LogWarning("Too many admin login attempts from {Address}.", HttpContext.Connection.RemoteIpAddress);
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            ModelState.AddModelError(string.Empty, $"Za dużo prób logowania. Spróbuj ponownie za {LoginLimiter.Window.TotalMinutes:0} minut.");
            return Page();
        }

        var expectedPassword = _configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(expectedPassword) || !string.Equals(expectedPassword, Password, StringComparison.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Nieprawidłowe hasło administratora.");
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "admin"),
            new(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Admin/Index");
    }
}
