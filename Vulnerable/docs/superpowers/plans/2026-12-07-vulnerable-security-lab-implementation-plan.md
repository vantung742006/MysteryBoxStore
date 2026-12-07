# MysteryBoxStore Vulnerable Security Lab Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a Security Lab area with isolated, fake-data exercises that can only be reached from Development on IPv4 or IPv6 loopback.

**Architecture:** Keep the lab in a separate MVC area and guard every area action with a Development-and-loopback authorization filter. SQLi and CSRF lab state use a separate `SecurityLabDbContext` and a separately approved local test database; no lab action receives the commerce `MysteryBoxDbContext`.

**Tech Stack:** ASP.NET Core MVC `net10.0`; EF Core SQL Server `10.0.12`; Razor; existing application host.

**Spec:** `../specs/2026-12-07-vulnerable-store-and-security-lab-design.md`

## Global Constraints

- This is Phase 6 and follows the five store phases in `2026-12-07-vulnerable-store-workflows-implementation-plan.md`.
- Work only in `Vulnerable`; never edit `Secure`.
- Keep every exercise local, fake-data-only, and isolated from commerce accounts, products, carts, orders, and login logs.
- Never use `DefaultConnection` for lab data. The only proposed lab database name is `MysteryBoxStore_SecurityLab`.
- No actual connection-string change, DB creation, schema, migration, seed, or DB write is authorized by this plan; each requires separate approval.
- Do not host or expose the site publicly, trust externally supplied forwarded-IP headers for the local-only gate, or connect to external systems.
- Keep demonstration behavior scoped to Security Lab routes; do not introduce new vulnerable behavior into store endpoints.
- No exploit payloads or real credentials/data are part of the planned documentation or fixtures.
- XSS, fake brute-force, and cookie/session demonstrations may use disposable in-memory state. The CSRF exercise must use fake state in the separately approved lab/test database. Any test that requires SQL persistence is blocked until the lab database/schema/fixture are separately approved.
- This later user decision supersedes the design spec's initial in-memory CSRF proposal: the CSRF exercise must persist only to the separate Security Lab test database.

## Review Focus

1. **Non-Development environment:** every lab route must be inaccessible outside Development. Pin with an authorization-filter test expecting Forbidden/NotFound and no action execution.
2. **IPv4/IPv6 boundary:** loopback is accepted for both address families; a non-loopback remote address is rejected. Pin all three cases in local-only guard tests.
3. **Connection isolation:** lab controller/service must not resolve or query `MysteryBoxDbContext`/`DefaultConnection`. Pin by inspecting DI registrations and using a lab-only fake provider in no-write tests; SQL integration remains blocked.
4. **Fake-only state and persistence:** exercise inputs/results may mention no real users or commerce records and must not survive as commerce state. Pin in each exercise's disposable-state test.
5. **XSS/CSRF demonstration scope:** any deliberately unsafe rendering or missing request validation is confined to the SecurityLab area and fake state. Pin with lab-only view/result tests; do not use commerce endpoints for the CSRF exercise.

---

## Planned File Map

### New files

- `Areas/SecurityLab/Controllers/SecurityLabController.cs`
- `Areas/SecurityLab/Filters/SecurityLabLocalOnlyFilter.cs`
- `Areas/SecurityLab/Views/SecurityLab/Index.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/SqlInjection.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/Xss.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/Csrf.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/BruteForce.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/CookiesSession.cshtml`
- `Areas/SecurityLab/Views/SecurityLab/Transport.cshtml`
- `Areas/SecurityLab/Models/ViewModels/XssExerciseViewModel.cs`
- `Areas/SecurityLab/Models/ViewModels/CsrfExerciseViewModel.cs`
- `Areas/SecurityLab/Models/ViewModels/BruteForceExerciseViewModel.cs`
- `Areas/SecurityLab/Models/ViewModels/CookieSessionExerciseViewModel.cs`
- `Areas/SecurityLab/Models/ViewModels/SqlInjectionExerciseViewModel.cs`
- `SecurityLab/SecurityLabDbContext.cs`
- `SecurityLab/Models/LabRecord.cs`
- `SecurityLab/Models/CsrfLabState.cs`
- `SecurityLab/Services/ISecurityLabData.cs` and a lab-only implementation
- `Vulnerable.Tests/MysteryBoxStore.Vulnerable.Tests.csproj` (same test-only dependencies/project reference as the store plan)
- `Vulnerable.Tests/SecurityLabLocalOnlyFilterTests.cs`
- `Vulnerable.Tests/SecurityLabFakeExerciseTests.cs`
- `README.md` in `Vulnerable`

### Existing files to modify

- `Program.cs` — register the local-only filter, lab route, and optional lab DB context only after configuration approval.
- `Views/Shared/_NavbarPartial.cshtml` — show the Security Lab link only in Development.
- `appsettings.json` — add a `SecurityLabConnection` key only after explicit configuration approval; do not write a real credential or replace `DefaultConnection`.
- Any new migration/snapshot for the lab database — generated only after separate schema/migration approval; never alter the commerce migration history for lab tables.

## Task 1: Add the Area Boundary and No-Database Exercises

**Depends on:** Phases 1–5 of the store plan for the requested sequence. The lab remains technically isolated from their controllers and data.

**Interfaces:**

- `SecurityLabController.Index()` GET.
- `SecurityLabController.Xss()` GET and `Xss(XssExerciseViewModel model)` POST.
- `SecurityLabController.Csrf()` GET and `Csrf(CsrfExerciseViewModel model)` POST.
- `SecurityLabController.BruteForce()` GET and `BruteForce(BruteForceExerciseViewModel model)` POST.
- `SecurityLabController.CookiesSession()` GET and `CookiesSession(CookieSessionExerciseViewModel model)` POST.
- `SecurityLabController.Transport()` GET.
- `SecurityLabLocalOnlyFilter : IAsyncAuthorizationFilter` rejects if environment is not Development or `RemoteIpAddress` is not loopback; IPv4 and IPv6 loopback are accepted.
- No controller action accepts `MysteryBoxDbContext`.

- [ ] Add the explicit `SecurityLab` area route and apply one shared local-only filter to every area action.
- [ ] Add `SecurityLabLocalOnlyFilterTests` first: Development+IPv4 loopback allowed, Development+IPv6 loopback allowed, non-loopback rejected, and non-Development rejected. Confirm the cases fail before implementing the filter; use synthetic `HttpContext` values and no DB provider.
- [ ] Add `SecurityLabFakeExerciseTests`: `BruteForceExercise_UsesOnlyFakeAccount` and `CookieSessionExercise_UsesLabStateOnly` mutate disposable fakes and leave commerce service/context registrations unused. CSRF persistence is tested only after the separate lab database is approved.
- [ ] Add the index page explaining local-only access, fake data, and the observable exercises; add the navbar link only for Development.
- [ ] Implement XSS exercise inputs/output with fake lab-only values; keep any deliberately unsafe rendering isolated to this view/action.
- [ ] Keep the CSRF action unavailable until the separate lab database/configuration/schema/fixture approvals are granted; after approval, mutate only the fake `CsrfLabStates` record and never invoke commerce endpoints.
- [ ] Implement brute-force demonstration against a fake in-memory lab identity; do not call AccountController or write LoginLogs.
- [ ] Implement lab-only cookie/session observations without changing the store authentication cookie configuration.
- [ ] Implement the transport page to report the current local request scheme; do not enable HTTPS redirects or external requests for the exercise.
- [ ] Build the project; expected: success. Unit/host checks: Development+IPv4 loopback and Development+IPv6 loopback reach the lab; non-loopback and non-Development requests are rejected before action execution.
- [ ] Run `dotnet test .\Vulnerable.Tests\MysteryBoxStore.Vulnerable.Tests.csproj`; expected: all local-only and fake-provider tests pass, with no SQL provider configured.
- [ ] Verify the in-memory XSS/brute-force/cookie-session exercises leave commerce services unused. No SQL-backed action, including CSRF, is tested in this task.

## Task 2: Add the Isolated SQL Exercise — Approval-Gated

**Interfaces:**

- `SecurityLabDbContext` exposes only lab-owned `DbSet<LabRecord> LabRecords` and `DbSet<CsrfLabState> CsrfLabStates`.
- Proposed `LabRecord`: `Id` (int identity primary key), `Name` (nvarchar(100)), `Category` (nvarchar(100)), and `Description` (nvarchar(500)); synthetic values only.
- Proposed `CsrfLabState`: `Id` (int identity primary key), `StateValue` (nvarchar(200) not null), and `UpdatedAt` (datetime2 not null); synthetic fixture rows only.
- `ISecurityLabData` provides the lab query boundary and never accepts a commerce context or user/order identifiers.
- `SecurityLabController.SqlInjection()` GET/POST operates only on lab records and returns lab-only observations.
- `SecurityLabController.Csrf()` GET/POST reads/updates only `CsrfLabStates` through `SecurityLabDbContext`; it never targets a commerce POST endpoint.

- [ ] Before implementation, obtain separate approval for the `MysteryBoxStore_SecurityLab` test database, `SecurityLabConnection` configuration, `LabRecords` and `CsrfLabStates` schemas, migration, and synthetic fixture loading. These are separate approvals; none is implied by approval of this plan.
- [ ] Register the lab context with its own connection string, only after configuration approval; verify no action falls back to `DefaultConnection`.
- [ ] Add the SQL exercise and its explanatory view using only synthetic `LabRecords`; add the CSRF exercise using only synthetic `CsrfLabStates`. Avoid copying commerce data or credentials.
- [ ] Propose a lab-only `CreateLabRecordsAndCsrfState` migration under `SecurityLab/Migrations/` and inspect its operations; do not run `database update` until separately authorized.
- [ ] **Blocked until approvals:** create the lab test database/tables, apply the migration, insert fixture rows, or run SQL-backed SQLi/CSRF exercise tests.
- [ ] After approval, verify lab queries return only the synthetic fixtures and that the commerce DB schema/data remains unchanged.

## Task 3: Add the Vulnerable README and Final Boundary Review

**Files:** `README.md`; review `Program.cs`, all `Areas/SecurityLab/**` files, and `Views/Shared/_NavbarPartial.cshtml`.

- [ ] Document that Vulnerable is intentionally unpatched; list plaintext demo passwords, the absence of login throttling and Antiforgery protection on store POSTs, the lab-only SQLi/XSS/CSRF/brute-force/cookie-session/HTTP demonstrations, and the deliberately weak cookie design (`HttpOnly=false`, `Secure=false` on HTTP localhost, conditional `SameSite=None`, finite expiry, logout clears cookie). Explain that modern browsers commonly require `Secure` with `SameSite=None` and may block third-party cookies, so the cross-site behavior is not guaranteed; explain fake-data use, warn against public deployment, and provide localhost Development run instructions.
- [ ] Verify every Security Lab action is covered by the same Development/loopback guard and no lab controller injects commerce services.
- [ ] Verify all lab navigation destinations resolve; hide the navigation entry outside Development.
- [ ] Build and perform read-only route checks for `/SecurityLab` in Development/loopback and rejection checks for non-Development/non-loopback contexts.
- [ ] Do not claim the SQL exercise is functional until its separately approved database, schema, fixture, and route have each been exercised.

## Test Matrix and Permission Status

| Test | Expected result | Permission status |
|---|---|---|
| Local-only guard with Development + IPv4 loopback | Lab request allowed | No DB; allowed after phase approval |
| Local-only guard with Development + IPv6 loopback | Lab request allowed | No DB; allowed after phase approval |
| Local-only guard with non-loopback address | Request rejected before action | No DB; allowed after phase approval |
| Local-only guard outside Development | Request rejected before action | No DB; allowed after phase approval |
| XSS/brute-force/cookie/session fake exercises | Only disposable lab state changes; no commerce writes | In-memory only; allowed after phase approval |
| `dotnet test .\Vulnerable.Tests\MysteryBoxStore.Vulnerable.Tests.csproj` | Local-only guard and fake-exercise tests pass | No DB; allowed after phase approval |
| SQL exercise using `LabRecords` | Results constrained to synthetic lab fixtures | **Blocked** pending separate DB/config/schema/migration/seed approval |
| CSRF exercise using `CsrfLabStates` | Only synthetic lab state changes; no commerce endpoint or table is touched | **Blocked** pending separate DB/config/schema/migration/seed approval |
| Browser cookie check on HTTP loopback | `HttpOnly=false`, no `Secure`, configured finite expiry, logout clears cookie; record if `SameSite=None` is rejected/not sent | **Blocked** for store sign-in until isolated test DB approval; lab fake-cookie observations do not depend on third-party cookie acceptance |
| Compare commerce database before/after SQL lab exercise | No commerce schema or row changes | **Blocked** until lab DB is approved and provisioned |
| Publish/deploy publicly or test against external hosts | Not performed | Prohibited |

## Approval Gates

- The Security Lab implementation itself requires separate phase approval.
- SQL exercise implementation and execution require separate approval for connection configuration, database creation, schema/migration, and fixture/seed operations.
- CSRF lab exercise implementation and execution require the same separately approved lab/test database and fixture; tests must never POST to commerce endpoints.
- The plan does not authorize `dotnet ef database update`, any seeder, any connection-string change, or edits to `Secure`.
