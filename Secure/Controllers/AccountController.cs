using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Secure.Data;
using MysteryBoxStore.Secure.Models;
using MysteryBoxStore.Secure.Models.ViewModels;
using MysteryBoxStore.Secure.Services;

namespace MysteryBoxStore.Secure.Controllers;

public class AccountController : BaseController
{
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly LoginAttemptLimiter _loginAttemptLimiter;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        MysteryBoxDbContext context,
        IPasswordHasher<User> passwordHasher,
        LoginAttemptLimiter loginAttemptLimiter,
        ILogger<AccountController> logger) : base(context)
    {
        _passwordHasher = passwordHasher;
        _loginAttemptLimiter = loginAttemptLimiter;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        if (await _context.Users.AnyAsync(user => user.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng.");
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = email,
            Password = string.Empty,
            Phone = (model.Phone ?? string.Empty).Trim(),
            Address = (model.Address ?? string.Empty).Trim(),
            CreatedAt = DateTime.UtcNow
        };
        user.Password = _passwordHasher.HashPassword(user, model.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đăng ký thành công. Vui lòng đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl, int? pendingProductId, int? pendingQuantity)
    {
        return View(new LoginViewModel
        {
            ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null,
            PendingAction = IsValidAddIntent(pendingProductId, pendingQuantity) ? "AddToCart" : null,
            PendingProductId = pendingProductId,
            PendingQuantity = pendingQuantity
        });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var email = (model.Email ?? string.Empty).Trim();
        var ipAddress = Limit(HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty, 50);
        if (!_loginAttemptLimiter.TryBeginAttempt(ipAddress, out var attempt, out var retryAfter))
        {
            _logger.LogWarning(
                "Login request throttled for client IP {ClientIp}; retry after {RetryAfterSeconds} seconds",
                ipAddress,
                Math.Ceiling(retryAfter.TotalSeconds));
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            Response.Headers["Retry-After"] = Math.Ceiling(retryAfter.TotalSeconds).ToString(
                System.Globalization.CultureInfo.InvariantCulture);
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác. Vui lòng thử lại sau.");
            return View(model);
        }

        using (attempt!)
        {
            User? user = null;
            if (ModelState.IsValid)
            {
                user = await _context.Users.SingleOrDefaultAsync(candidate => candidate.Email == email);
            }

            var verificationResult = user is not null && user.IsActive && !user.IsDeleted
                ? _passwordHasher.VerifyHashedPassword(user, user.Password, model.Password)
                : PasswordVerificationResult.Failed;
            var isSuccess = ModelState.IsValid && verificationResult != PasswordVerificationResult.Failed;

            if (isSuccess && verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user!.Password = _passwordHasher.HashPassword(user, model.Password);
            }

            _context.LoginLogs.Add(new LoginLog
            {
                UserId = user?.Id,
                EmailAttempted = email.Length <= 200 ? email : email[..200],
                IpAddress = ipAddress,
                UserAgent = string.Empty,
                IsSuccess = isSuccess,
                AttemptedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

        if (!isSuccess || user is null)
        {
            attempt!.Complete(succeeded: false);
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
            return View(model);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.IsAdmin ? "Admin" : "User")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
        attempt!.Complete(succeeded: true);

        if (model.PendingAction == "AddToCart" &&
            IsValidAddIntent(model.PendingProductId, model.PendingQuantity))
        {
            return RedirectToAction(
                nameof(ContinueAction),
                new { productId = model.PendingProductId, quantity = model.PendingQuantity });
        }

        if (Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl!);
        }

            return RedirectToAction("Index", "Home");
        }
    }

    [Authorize]
    [HttpGet]
    public IActionResult ContinueAction(int? productId, int? quantity)
    {
        if (!IsValidAddIntent(productId, quantity))
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel
        {
            PendingAction = "AddToCart",
            PendingProductId = productId,
            PendingQuantity = quantity
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private static bool IsValidAddIntent(int? productId, int? quantity)
    {
        return productId > 0 && quantity is >= 1 and <= 99;
    }

    private static string Limit(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
