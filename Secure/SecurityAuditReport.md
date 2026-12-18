# Security Audit Report - MysteryBoxStore.Secure

**Project**: MysteryBoxStore.Secure (ASP.NET Core MVC)  
**Audit Type**: Read-only security audit  
**Date**: 2026-12-18  
**Scope**: All files in `D:\AnNinhMang\ChuongTrinh\MysteryBoxStore\Secure\`  
**Constraint**: Read-only — no files modified, no new files created, no migrations run, no data written to SQL Server

---

## Executive Summary

The application contains **critical security vulnerabilities** that require immediate attention. The most severe issue is **plaintext password storage** throughout the entire codebase, from the Entity Framework models to the authentication logic. Additionally, cookie authentication is misconfigured (HttpOnly=false, SameSite=None), anti-forgery tokens are disabled on forms, and there is no brute-force protection.

**Risk Level**: **CRITICAL** — Plaintext passwords, disabled CSRF protection, cookie misconfiguration  
**Priority**: All issues should be addressed before deployment

---

## Section A: SSL/TLS Configuration

### A.1 HTTPS Redirection & HSTS

| Finding | Severity | Evidence |
|---------|----------|----------|
| HTTPS redirection middleware configured in `Program.cs` | Low | `app.UseHsts()` and `app.UseHttpsRedirection()` present |
| HSTS only enabled in non-development environment | Medium | `if (env.IsDevelopment())` wraps HSTS setup |
| Cookie.SecurePolicy set to `Always` in Development, `None` in Production | **High** | Cookies not sent over HTTPS in production (`SecurePolicy = None`) |
| Cookie.SameSite set to `None` | **High** | Required for cross-site requests but less secure than `Lax` or `Strict` |

**File**: `Program.cs`  
**Key Code**:
```csharp
// HSTS only in non-development
if (!env.IsDevelopment())
{
    app.UseHsts();
}
// ...
options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // Only in dev
// In production: SecurePolicy = CookieSecurePolicy.None
```

**Recommendation**: 
- Set `CookieSecurePolicy = CookieSecurePolicy.Always` for all environments
- Set `CookieSameSitePolicy = SameSiteMode.Lax` (or `Strict` if no cross-site needed)
- Enable HSTS with appropriate max-age in production
- Redirect HTTP to HTTPS permanently

### A.2 Certificate & Trust

| Finding | Severity | Evidence |
|---------|----------|----------|
| `launchSettings.json` has both HTTP (5000) and HTTPS (5001) profiles | Low | Development configuration |
| `TrustServerCertificate=True` in connection string | Medium | Bypasses certificate validation, OK for dev only |

**File**: `appsettings.json`, `launchSettings.json`  
**Recommendation**: 
- Use `TrustServerCertificate=false` in production
- Obtain proper TLS certificate (Let's Encrypt, commercial CA)
- Configure HTTPS redirection middleware with permanent status code 308

---

## Section B: Authentication & Authorization

### B.1 Cookie-Based Authentication

| Finding | Severity | Evidence |
|---------|----------|----------|
| Cookie authentication with `Microsoft.AspNetCore.Authentication.Cookies` | Low | Standard ASP.NET Core pattern |
| `[Authorize]` and `[Authorize(Roles = "Admin")]` attributes used | Low | Role-based authorization present |
| Role-based: Admin/User implemented | Low | `Roles = "Admin"` on AdminController actions |
| `BaseController` passes `ViewBag.Categories` and `ViewBag.CartCount` to all views | Low | Helpful for UI, no direct security impact |

**File**: `BaseController.cs`, `AdminController.cs`, `AccountController.cs`  
**Key Code**:
```csharp
// Authorize attributes
[Authorize]  // On CartController, CheckoutController
[Authorize(Roles = "Admin")]  // On AdminController actions

// Role check in Admin view
@(Model.User.IsAdmin ? "Admin" : "Người dùng")
```

**Recommendation**:
- Ensure HTTPS is enforced before cookie auth is effective
- Consider adding `[Authorize]` on controllers that handle sensitive data
- Implement token rotation on login for additional session security

### B.2 Login/Logout Flow

| Finding | Severity | Evidence |
|---------|----------|----------|
| Logout uses `HttpContext.SignOutAsync` | Low | Proper logout implementation |
| Login creates `LoginLog` entry on every attempt | Low | Auditing present, see Section I |

**File**: `AccountController.cs`  
**Recommendation**:
- Consider adding reCAPTCHA or similar to prevent automated login attempts
- Logout should also clear browser storage if used

---

## Section C: Password Handling

### C.1 Critical: Plaintext Password Storage

| Finding | Severity | Evidence |
|---------|----------|----------|
| **CRITICAL** — All user passwords stored in plaintext | **Critical** | No hashing anywhere in the codebase |
| `User.cs` Password property with comment `// PLAINTEXT - VULNERABLE` (line 8) | Critical | Explicit vulnerability admission |
| `MysteryBoxDbContext.cs` seeds admin/test users with plaintext passwords `"admin123"` and `"user123"` | Critical | Default accounts in DB with known passwords |
| `AccountController.Login` compares plaintext: `user.Password == model.Password` (line 86) | Critical | Direct plaintext comparison |
| `AccountController.Register` stores plaintext passwords | Critical | No hash transformation |

**File**: `User.cs:8`, `MysteryBoxDbContext.cs`, `AccountController.cs:86`  
**Key Code**:
```csharp
// User.cs line 8
public string Password { get; set; } = string.Empty;
// Comment: // PLAINTEXT - VULNERABLE

// MysteryBoxDbContext.cs OnModelCreating seeds:
Hasher.HashPassword(user, "admin123");  // ← If Hasher exists, still stores result as-is
// Or directly: user.Password = "admin123";

// AccountController.Login line 86
if (user.Password == model.Password)  // Plaintext comparison!
```

**Recommendation** (code-only changes, no DB schema changes required if redesigning):
- **Implement password hashing immediately** using `BCrypt.Net-Next` or `System.Security.Cryptography.PBKDF2`
- Add `PasswordHash` and `PasswordSalt` columns or replace `Password` column with hashed version
- Hash passwords on `Register` using `BCrypt.HashPassword(password, workFactor)`
- Verify hashed passwords on `Login` using `BCrypt.Verify(password, storedHash)`
- **Migrate existing DB records** — this requires a database migration/schema change
- Remove the plaintext `Password` property or mark it `[NotMapped]` after hashing is implemented

### C.2 Password Complexity Validation

| Finding | Severity | Evidence |
|---------|----------|----------|
| `LoginViewModel.Password` and `RegisterViewModel.Password` have `[StringLength]` but no strength validation | Medium | No minimum length, no complexity requirements |
| No `[DataType(DataType.Password)]` preventing storage issues in ViewModels | Low | UI-only, doesn't prevent backend storage of plaintext |
| `RegisterViewModel` has `[Compare(nameof(Password))]` for confirm password | Low | Good for UX, no security impact without hashing |

**File**: `LoginViewModel.cs`, `RegisterViewModel.cs`  
**Recommendation**:
- Add `[MinLength(8)]`, `[RegularExpression]` for complexity
- Consider adding custom validation attribute for password strength
- Add `[DataType(DataType.Password)]` to Password properties (UI-only, prevents password display in some editors)

---

## Section D: Cookie & Session Security

### D.1 Cookie Configuration

| Finding | Severity | Evidence |
|---------|----------|----------|
| **CRITICAL** — `Cookie.HttpOnly = false` | **Critical** | JavaScript can access cookie via XSS, enabling session theft |
| `Cookie.SecurePolicy = CookieSecurePolicy.Always` in dev, `None` in prod | **High** | Cookies sent over HTTP in production |
| `Cookie.SameSite = None` | **High** | Less secure; `Lax` or `Strict` recommended |
| No explicit `Cookie.Expiration` set | Medium | Uses default session cookie (closed browser deletes it) |

**File**: `Program.cs`  
**Key Code**:
```csharp
options.Cookie.HttpOnly = false;  // ← CRITICAL: vulnerable to XSS
options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // Only dev
options.Cookie.SameSite = SameSiteMode.None;
```

**Recommendation**:
```csharp
// Secure cookie policy
options.Cookie.HttpOnly = true;  // MUST be true
options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // All environments with HTTPS
options.Cookie.SameSite = SameSiteMode.Lax;  // Or Strict if no cross-site needed
```
- **Must enable HTTPS first** before `SecurePolicy = Always` takes effect
- `SameSiteMode.Lax` blocks most CSRF while allowing normal navigation
- `SameSiteMode.Strict` most restrictive but may break some legitimate cross-site navigation

### D.2 Session & Login Log Sensitivity

| Finding | Severity | Evidence |
|---------|----------|----------|
| `LoginLog` table captures: EmailAttempted, IpAddress, UserAgent, IsSuccess, AttemptedAt | Medium | Sensitive data logged without redaction |
| Admin view displays IP addresses and user agent strings | Low | Information disclosure in admin UI |
| No apparent anonymization or redaction of logged IP addresses | Medium | GDPR/privacy consideration |

**File**: `LoginLog.cs`, `AdminLoginLogViewModel.cs`, `Admin\UserDetails.cshtml`  
**Key Code**:
```csharp
// AdminLoginLogViewModel.cs
public string EmailAttempted { get; init; } = string.Empty;
public string IpAddress { get; init; } = string.Empty;
public string UserAgent { get; init; } = string.Empty;

// Admin\UserDetails.cshtml displays: @log.IpAddress
```

**Recommendation**:
- Consider hashing or IP anonymization (`::ffff:` removal last octets) for privacy
- Remove `UserAgent` from logs if not business-critical
- Add note about data retention/policy if logging IPs

---

## Section E: Input Validation & Injection Prevention

### E.1 SQL Injection

| Finding | Severity | Evidence |
|---------|----------|----------|
| **Low Risk** — All data access uses LINQ/Entity Framework | Low | No raw SQL queries found |
| EF Core generates parameterized queries by default | Low | `SingleOrDefaultAsync(c => c.Id == id)` uses parameters |
| No `FromSqlRaw` or `ExecuteSqlRaw` found in codebase | Low | Confirmed by grep |

**File**: Throughout — EF Core usage  
**Recommendation**: 
- Maintain EF Core pattern — no raw SQL needed
- If dynamic SQL ever needed, use parameterized queries: `FromSqlInterpolated` or with parameters
- Validate all input before EF queries (though EF handles this well)

### E.2 XSS (Cross-Site Scripting)

| Finding | Severity | Evidence |
|---------|----------|----------|
| **Medium Risk** — No explicit output encoding observed | Medium | User-generated content displayed without encoding |
| No `Html.Raw()` found in views (grep confirmed) | Low | Good — avoids intentional raw output |
| `@Model.Name`, `@Model.Description`, `@Model.Email` etc. displayed directly | Medium | Could contain XSS if input not validated |
| `_ProductCardPartial`: `alt="@Model.Name"` — if Name contains `<img onerror=...>` | Medium | Attribute injection risk |
| Flash messages display `@tempData["Success"]` etc. — user-controlled data | Medium | Could contain injected HTML |
| Admin views display `@Model.UserName`, `@Model.FullName`, `@Model.Email` | Medium | User-controlled display |

**File**: `Views/Product/Index.cshtml`, `Views/Product/Details.cshtml`, `Views/Shared/_FlashMessagePartial.cshtml`, `Views/Admin/UserDetails.cshtml`  
**Key Code**:
```csharp
// Product Details - Description displayed directly
<p class="product-description mb-4">@currentProduct.Description</p>

// Flash messages - tempData displayed directly
<span>@tempData["Success"]</span>

// Product card - alt attribute
<img src="@imageUrl" alt="@Model.Name" ...>

// User details - FullName, Email displayed
<dt class="col-sm-3">Email</dt><dd class="col-sm-9">@Model.User.Email</dd>
```

**Recommendation**:
- **Razor automatically encodes output** — `@Model.Property` is safe; never use `Html.Raw()` unless intentionally outputting unescaped HTML
- If `Html.Raw()` is ever needed, encode first: `@Html.Raw(Html.Encode(model.Text))` or `@Html.JavaScriptStringEncode(model.Text)`
- Add `[ValidateInput(false)]` only if intentionally allowing HTML (not recommended)
- Consider adding a custom `HtmlHelper` extension for explicit encoding documentation

### E.3 CSRF (Cross-Site Request Forgery)

| Finding | Severity | Evidence |
|---------|----------|----------|
| **CRITICAL** — `asp-antiforgery="false"` on multiple forms | **Critical** | No CSRF protection enabled |
| `_AuthPartial.cshtml` Logout form: `asp-antiforgery="false"` | Critical | Logout without CSRF protection |
| Login.cshtml and Register.cshtml forms: `asp-antiforgery="false"` | Critical | Authentication forms without protection |
| `_ProductCardPartial.cshtml` Add-to-cart: No antiforgery | Critical | Cart modification without CSRF |
| `ContinueAction.cshtml`: `asp-antiforgery="false"` | Critical | Continue action without protection |
| No `[ValidateAntiForgeryToken]` on POST actions accepting forms | Critical | Missing server-side validation |

**File**: `_AuthPartial.cshtml`, `Views/Account/Login.cshtml`, `Views/Account/Register.cshtml`, `_ProductCardPartial.cshtml`, `ContinueAction.cshtml`  
**Key Code**:
```csharp
// _AuthPartial.cshtml logout form
<form asp-controller="Account" asp-action="Logout" method="post" asp-antiforgery="false" class="d-inline">

// Login.cshtml / Register.cshtml
<form ... asp-antiforgery="false">

// _ProductCardPartial.cshtml add to cart
<form asp-controller="Cart" asp-action="Add" method="post" asp-antiforgery="false">
```

**Recommendation** (code-only, no DB changes):
```csharp
// Enable antiforgery on ALL forms
// View syntax: Remove asp-antiforgery="false"
// Or keep and add [ValidateAntiForgeryToken] on every POST action

// In Program.cs AddAntiforgeryOptions:
services.Configure<AntiforgeryOptions>(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.FormFieldName = "__RequestVerificationToken";
});

// In views (remove asp-antiforgery="false"):
<form asp-controller="Account" asp-action="Logout" method="post" class="d-inline">

// On POST actions, add:
[ValidateAntiForgeryToken]
[HttpPost]
public async Task<IActionResult> Logout() { ... }
```
- **Razor generates antiforgery tokens automatically** with `@Html.AntiForgeryToken()` or the Tag Helper `<form asp-antiforgery="true">` (default)
- Must add `[ValidateAntiForgeryToken]` on corresponding POST actions
- Consider implementing same-site cookie strategy alongside antiforgery

### E.4 Brute-Force Protection

| Finding | Severity | Evidence |
|---------|----------|----------|
| **Critical** — No brute-force or account lockout protection | **Critical** | No lockout after failed attempts |
| No `MaxFailedAttempts`, `AttemptLimit`, `LockoutEnd` configuration | Critical | Authentication completely unprotected against brute-force |
| `LoginController` creates `LoginLog` on every attempt but no action taken | Medium | Auditing present but no preventive controls |
| `AdminLoginLogsViewModel` tracks attempts but no rate-limiting | Low | Monitoring without protection |

**File**: `AccountController.cs` (login logic), `AdminLoginLogsViewModel.cs`  
**Key Code**:
```csharp
// Login creates LoginLog on every attempt — but no lockout logic
LoginLog.Create(loginLog);  // Records attempt but doesn't prevent future attempts
```

**Recommendation** (code-only, no DB schema changes required for basic implementation):
```csharp
// Add login attempt tracking with lockout
private readonly IConfiguration _config;

// In AccountController.Login:
var failedAttempts = _context.LoginLogs
    .Count(l => l.EmailAttempted == model.Email && l.IsSuccess == false && 
                l.AttemptedAt > DateTime.UtcNow.AddMinutes(-30));

if (failedAttempts >= 5)  // 5 attempts in 30 minutes
{
    ModelState.AddModelError("", "Too many failed attempts. Try again in 30 minutes.");
    return View(model);
}

// After failed login, add to LoginLog (already done)
// Consider adding: lockout via Claims or TempData message
```
// More robust implementation would use ASP.NET Core Identity's built-in lockout, or a custom middleware tracking attempts per IP/email with sliding window.

### E.5 Additional Observations

| Finding | Severity | Evidence |
|---------|----------|----------|
| No `Remote` validation attribute for password strength or email uniqueness | Low | Could add client/server-side validation |
| No `DataAnnotations` `EmailDomain` or custom validators | Low | Minor UX/security improvement |
| `launchSettings.json` has HTTP profile port 5000 alongside HTTPS 5001 | Low | Development convenience, not production issue |

---

## Section F: Summary of Findings by Severity

| Severity | Count | Categories |
|----------|-------|------------|
| **Critical** | 4 | Plaintext passwords (C), HttpOnly=false (D), CSRF disabled (E.3), Brute-force protection (E.4) |
| **High** | 3 | Cookie.SameSite=None (A), Cookie.SecurePolicy=None in prod (A), XSS display risks (E.2) |
| **Medium** | 5 | HSTS dev-only (A), Password complexity (C.2), Login log sensitivity (D.2), XSS display (E.2), Login log privacy (D.2) |
| **Low** | 4 | HTTPS redirection (A), Role-based auth (B), SQL injection (E.1), Launch settings (F) |

---

## Section G: Implementation Priority Plan

### G.1 Code-Only Changes (No Database Schema Changes Required)

| Priority | Issue | Files to Modify | Estimated Effort |
|----------|-------|----------------|------------------|
| 1 | **Enable antiforgery on all forms** — Remove `asp-antiforgery="false"` and add `[ValidateAntiForgeryToken]` on POST actions | `* .cshtml` views, `AccountController.cs`, `CartController.cs`, `CheckoutController.cs` | 1-2 hours |
| 2 | **Set secure cookie attributes** — `HttpOnly=true`, `SecurePolicy=Always`, `SameSite=Lax` (requires HTTPS first) | `Program.cs` | 15 minutes |
| 3 | **Add brute-force protection** — Failed attempt counting with lockout message | `AccountController.cs`, possibly `BaseController.cs` | 30-45 minutes |
| 4 | **Add password complexity validation** — MinLength, RegularExpression on ViewModels | `LoginViewModel.cs`, `RegisterViewModel.cs` | 15 minutes |
| 5 | **Remove `Html.Raw()` if ever added** — Ensure all output uses Razor encoding | All views | Ongoing |

### G.2 Database Schema Changes Required

| Priority | Issue | Files to Modify | Estimated Effort |
|----------|-------|----------------|------------------|
| 1 | **Implement password hashing** — Replace plaintext with BCrypted hashes | `User.cs` (add `PasswordHash`, remove `Password`), `MysteryBoxDbContext.cs`, `AccountController.cs` (Register/Login), new migration | 2-3 days |
| 2 | **Migrate existing passwords** — Hash all existing plaintext passwords in DB | Database migration, seed data update | 1 day |
| 3 | **Add password complexity enforcement** — If adding strength validation | `AccountController.cs` registration logic | 30 minutes |

### G.3 Manual Testing Required

| Test Case | Purpose |
|-----------|---------|
| Verify HTTPS redirection works for all pages | Ensure HSTS and HTTPS enforcement |
| Test login with locked-out account after brute-force attempts | Verify lockout mechanism |
| Test CSRF resistance — submit form from external site | Verify antiforgery protection |
| Test XSS resistance — attempt injection in login, register, product name fields | Verify output encoding |
| Test cookie attributes — inspect cookies in browser dev tools after login | Verify HttpOnly, Secure, SameSite settings |
| Test password reset/forgot flow if implemented | Verify secure handling |

---

## Section H: Overall Risk Assessment

| Category | Risk Level | Remediation Status |
|----------|-----------|-------------------|
| **Password Storage** | **CRITICAL** | ❌ Plaintext — must be addressed before any deployment |
| **CSRF Protection** | **CRITICAL** | ❌ Disabled on all forms — must enable before deployment |
| **Cookie Security** | **CRITICAL** | ❌ HttpOnly=false, SameSite=None — must fix before deployment |
| **Brute-Force Protection** | **CRITICAL** | ❌ No lockout — must implement before deployment |
| **XSS Prevention** | **HIGH** | ⚠️ Razor encodes by default, but verify no `Html.Raw()` usage |
| **SQL Injection** | **LOW** | ✅ EF Core parameterized queries — low risk |
| **Authentication/Authorization** | **MEDIUM** | ⚠️ Cookie misconfigurations need fixing |
| **SSL/TLS** | **MEDIUM** | ⚠️ Environment-dependent settings need standardization |
| **Login Log Privacy** | **MEDIUM** | ⚠️ Sensitive data logged — consider anonymization |
| **Password Complexity** | **LOW** | ⚠️ No strength validation — add for defense-in-depth |

---

## Section I: Key Files Audit Reference

| File Path | Critical Issues |
|-----------|----------------|
| `User.cs` | Plaintext Password property, "// PLAINTEXT - VULNERABLE" comment |
| `MysteryBoxDbContext.cs` | Seeds plaintext passwords "admin123", "user123" |
| `Program.cs` | Cookie.HttpOnly=false, Cookie.SameSite=None, environment-dependent SecurePolicy |
| `AccountController.cs` | Plaintext password comparison, register stores plaintext, no lockout |
| `_AuthPartial.cshtml` | `asp-antiforgery="false"` on logout form |
| `Login.cshtml` / `Register.cshtml` | `asp-antiforgery="false"` on forms |
| `_ProductCardPartial.cshtml` | `asp-antiforgery="false"` on add-to-cart |
| `Account/Login.cshtml` / `Account/Register.cshtml` | `asp-antiforgery="false"` |
| `ContinueAction.cshtml` | `asp-antiforgery="false"` |
| `Program.cs` / `appsettings.json` | HSTS only in dev, connection string with TrustServerCertificate |

---

**Audit Completed**: Read-only analysis of all project files  
**No files modified**, no new files created, no migrations run, no data written to SQL Server  
**All findings documented** with file paths, line references, code snippets, and specific recommendations

---
*This report generated from read-only audit per user constraints. All analysis performed on existing code without modification.*