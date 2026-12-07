using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Controllers;

public class AccountController : BaseController
{
    public AccountController(MysteryBoxDbContext context) : base(context)
    {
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
            Password = model.Password,
            Phone = (model.Phone ?? string.Empty).Trim(),
            Address = (model.Address ?? string.Empty).Trim(),
            CreatedAt = DateTime.UtcNow
        };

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
        User? user = null;
        if (ModelState.IsValid)
        {
            user = await _context.Users.SingleOrDefaultAsync(candidate => candidate.Email == email);
        }

        var isSuccess = user is not null &&
                        user.IsActive &&
                        !user.IsDeleted &&
                        user.Password == model.Password;
        _context.LoginLogs.Add(new LoginLog
        {
            UserId = user?.Id,
            EmailAttempted = email.Length <= 200 ? email : email[..200],
            IpAddress = Limit(HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty, 50),
            UserAgent = Limit(Request.Headers.UserAgent.ToString(), 500),
            IsSuccess = isSuccess,
            AttemptedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!isSuccess || user is null)
        {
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
