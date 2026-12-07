# MysteryBoxStore Vulnerable Store Workflows Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the Vulnerable store's Account, Cart, Checkout, Profile, and Admin workflows in five separately approved phases.

**Architecture:** Keep the existing ASP.NET Core MVC application and `MysteryBoxDbContext`; add cookie authentication and focused controllers/view models, and centralize user-scoped cart operations in a small cart service. Reuse the existing `User`, `CartItem`, `Product`, `Order`, `OrderDetail`, and `LoginLog` entities; add only the two approved account-state fields, behind a separate schema/migration approval gate.

**Tech Stack:** ASP.NET Core MVC `net10.0`; EF Core SQL Server `10.0.12`; Razor; existing Bootstrap assets.

**Spec:** `../specs/2026-12-07-vulnerable-store-and-security-lab-design.md`

## Global Constraints

- Work only in `Vulnerable`; do not edit `Secure`.
- Preserve `DefaultConnection`; do not change the actual connection string.
- Do not reset, migrate, seed, or write to any database without separate explicit approval.
- Never use `MysteryBoxStore_Vulnerable` for state-changing tests.
- No migration generation or application is authorized by this plan.
- Keep plaintext demo-password behavior; do not add hashing, lockout, rate limiting, or security changes outside the approved baseline.
- Preserve the Vulnerable baseline's deliberate absence of Antiforgery tokens/validation on commerce POST endpoints, including account, cart, checkout, and Admin mutations. Razor POST forms must explicitly opt out of generated hidden tokens (`asp-antiforgery="false"`); do not add antiforgery filters/attributes. This is intentional and is not the Security Lab CSRF exercise.
- Authentication rejects inactive/deleted accounts at sign-in; an already-issued cookie is not revalidated for either flag and remains valid until expiry.
- Design the store authentication cookie with `HttpOnly=false`, `Secure=false` on HTTP localhost, `SameSite=None` only for the intended cross-site experiment, an explicit finite expiry, and sign-out that deletes the cookie. Do not assume browsers will accept/send it.
- Use EF Core/LINQ for store queries; keep the SQL injection exercise confined to the separate Security Lab.
- Do not add product, stock, payment, shipping, or other schema fields not already present.
- Complete phases in order: Account → Cart → Checkout → Profile → Admin. Approval for one phase does not authorize the next.
- A build and read-only route checks are permitted after a phase is approved. Any registration, login-log insert, cart mutation, order creation, profile update, lock/unlock, or soft-delete test is blocked until an isolated test database is separately approved and configured.
- The project has no test project today. The plan adds a `net10.0` xUnit project using pure validation/authorization tests and hand-written fakes only; it must not reference an EF test database provider or persist data. Add test packages only to that new test project, without changing application package versions.
- Do not claim write-path behavior verified from compilation, unit tests, or GET requests.

## Review Focus

1. **Malformed/omitted form values and limits:** invalid quantities, missing required fields, oversized recipient values, and invalid identifiers must return validation errors without writes. Pin with `AccountViewModelTests`, `CartViewModelTests`, and `CheckoutViewModelTests`; write-path execution remains gated.
2. **Cross-account identifiers:** a user must not view or mutate another user's cart, profile, or orders by changing an ID. Pin in Cart, Profile, and Checkout ownership tests; database-backed execution is gated.
3. **Client-tampered prices and totals:** checkout totals and order-line prices must come from current Product rows, never posted values. Pin in Checkout tests; execution is gated.
4. **Authentication continuation and role boundaries:** pending add-to-cart intent must resume once after login; non-admins must not reach Admin actions. Pin in Account/Cart and Admin route tests; write paths are gated.
5. **Account state and retained history:** inactive/deleted users cannot sign in, but existing cookies remain valid until expiry; soft delete preserves orders and login-log rows. Pin in `AccountViewModelTests` for input rules and `AdminAuthorizationTests` for role policy; database-backed state/history execution is gated.

---

## Planned File Map

### Existing files to modify

- `Program.cs` — register cookie authentication/authorization and middleware in the required order; keep the current SQL Server registration.
- `Models/User.cs` — add `IsActive` and `IsDeleted` only after schema approval is granted.
- `Data/MysteryBoxDbContext.cs` — configure defaults and the approved User relationship behavior only after schema approval.
- `Controllers/BaseController.cs` — preserve existing category/cart-count view data and use the authenticated user claim consistently.
- `Views/Shared/_AuthPartial.cshtml` — point account/admin links only at implemented routes; remove existing Admin Products/Orders links because those features are not in scope.
- `Views/Shared/_NavbarPartial.cshtml` — show the real Cart route/count and retain working account links.
- `Views/Shared/_FooterPartial.cshtml` — retain only confirmed application routes; do not create substitute destinations for missing routes.
- `Views/Shared/_CartPartial.cshtml` — replace its disconnected, controller/action-sensitive markup with the implemented cart view model and real Cart/Checkout destinations, or remove its use if the final layout does not render it.
- `Views/Product/Details.cshtml` — connect Add and Buy Now to the implemented POST actions, preserve quantity, and resume the pending add after login.
- `Views/Shared/_ProductCardPartial.cshtml` — keep its detail link valid and align any added cart action with the same flow.

### New files, by phase

- Test support: `Vulnerable.Tests/MysteryBoxStore.Vulnerable.Tests.csproj` (project reference `..\Vulnerable\MysteryBoxStore.Vulnerable.csproj`; test-only `Microsoft.NET.Test.Sdk`, xUnit, and runner packages); `Vulnerable.Tests/AccountViewModelTests.cs`; `Vulnerable.Tests/CartViewModelTests.cs`; `Vulnerable.Tests/CheckoutViewModelTests.cs`; `Vulnerable.Tests/ProfileViewModelTests.cs`; `Vulnerable.Tests/AdminAuthorizationTests.cs`. Tests use no SQL/EF test provider and no persistent store.
- Phase 1: `Controllers/AccountController.cs`; `Models/ViewModels/RegisterViewModel.cs`; `Models/ViewModels/LoginViewModel.cs`; `Views/Account/Register.cshtml`; `Views/Account/Login.cshtml`; `Views/Account/ContinueAction.cshtml`.
- Phase 2: `Controllers/CartController.cs`; `Services/ICartService.cs`; `Services/CartService.cs`; `Models/ViewModels/CartViewModel.cs`; `Models/ViewModels/CartItemViewModel.cs`; `Models/ViewModels/AddCartItemViewModel.cs`; `Models/ViewModels/UpdateCartItemViewModel.cs`; `Models/ViewModels/CartOperationResult.cs`; `Views/Cart/Index.cshtml`.
- Phase 3: `Controllers/CheckoutController.cs`; `Models/ViewModels/CheckoutViewModel.cs`; `Models/ViewModels/OrderConfirmationViewModel.cs`; `Views/Checkout/Index.cshtml`; `Views/Checkout/Confirmation.cshtml`.
- Phase 4: `Controllers/ProfileController.cs`; `Models/ViewModels/ProfileViewModel.cs`; `Models/ViewModels/OrderListViewModel.cs`; `Models/ViewModels/OrderDetailsViewModel.cs`; `Views/Profile/Index.cshtml`; `Views/Profile/Orders.cshtml`; `Views/Profile/OrderDetails.cshtml`.
- Phase 5: `Controllers/AdminController.cs`; `Models/ViewModels/AdminUserListViewModel.cs`; `Models/ViewModels/AdminUserDetailsViewModel.cs`; `Models/ViewModels/AdminLoginLogsViewModel.cs`; `Views/Admin/Index.cshtml`; `Views/Admin/Users.cshtml`; `Views/Admin/UserDetails.cshtml`; `Views/Admin/LoginLogs.cshtml`.
- Schema-gated only: `Migrations/<timestamp>_AddUserAccountStatusAndSoftDelete.cs`, its designer, and the snapshot update, generated only after separate permission. Do not hand-edit `InitialCreate` or the existing snapshot to conceal pending changes.

## Phase 1: Account

**Files:** `Program.cs`, `Models/User.cs`, `Data/MysteryBoxDbContext.cs`, new Account files above, `Views/Shared/_AuthPartial.cshtml`.
**Depends on:** Existing schema review. The inactive/deleted account checks cannot be exercised against SQL Server until the separate two-column schema gate is approved.

**Interfaces:**

- `AccountController.Register()` GET and `AccountController.Register(RegisterViewModel model)` POST.
- `AccountController.Login(string? returnUrl, int? pendingProductId, int? pendingQuantity)` GET and `AccountController.Login(LoginViewModel model)` POST.
- `AccountController.Logout()` POST.
- `RegisterViewModel`: `FullName`, `Email`, `Password`, `ConfirmPassword`, `Phone`, `Address`, with required/compare/length validation matching current database limits.
- `LoginViewModel`: `Email`, `Password`, optional local `ReturnUrl`, optional `PendingAction`, product ID, and quantity.
- The login identity carries `ClaimTypes.NameIdentifier`, `ClaimTypes.Name`, and `ClaimTypes.Role`; update `BaseController` to read the name-identifier claim and `_AuthPartial` to read the standard role claim.

- [ ] Add `AccountViewModelTests` first: missing required registration values and mismatched password confirmation are invalid. Run the new cases and confirm they fail before implementation, then add registration/login view models and validate them against existing column limits; do not add a password hasher.
- [ ] Run `dotnet test .\Vulnerable.Tests\MysteryBoxStore.Vulnerable.Tests.csproj`; expected: Account validation tests pass without creating a database or writing persistent data.
- [ ] Add cookie authentication and `UseAuthentication()` before `UseAuthorization()`; keep login/logout on the existing HTTP localhost profile and do not alter the SQL connection.
- [ ] Add Account GET/POST actions: reject duplicate email; record each login attempt using the existing `LoginLogs` table; accept only active, non-deleted accounts for new sign-ins; issue claims and redirect only to local return paths.
- [ ] Add Login/Register/ContinueAction views and preserve a validated pending add-to-cart intent through sign-in without writing a guest cart. Phase 2 completes the POST continuation once `Cart/Add` exists.
- [ ] Inspect `InitialCreate`, model snapshot, and current model consistency before any future schema work. The `IsActive`/`IsDeleted` columns require a separately approved migration and database application before the flag-dependent login path can be run against SQL Server.
- [ ] Run `dotnet build .\Vulnerable\MysteryBoxStore.Vulnerable.csproj`; expected: build succeeds without changing EF package versions.
- [ ] Read-only check: GET `/Account/Register` and `/Account/Login` returns 200 in Development against an available database; confirm no rows were changed.
- [ ] **Blocked until isolated test DB approval:** register a user, test duplicate email against persisted data, POST a login (because it writes LoginLogs), verify cookie claims/logout, or test inactive/deleted sign-in.

## Phase 2: Cart

**Files:** new Cart controller/service/view-model/view files; `Program.cs`; `Views/Product/Details.cshtml`; `Views/Shared/_CartPartial.cshtml`; `Views/Shared/_NavbarPartial.cshtml`; `Views/Shared/_FooterPartial.cshtml`; `Views/Shared/_ProductCardPartial.cshtml`; `Views/Shared/_AuthPartial.cshtml`.
**Depends on:** Phase 1 authentication and the Account pending-action continuation.

**Interfaces:**

- `ICartService.GetAsync(int userId, CancellationToken cancellationToken) -> Task<CartViewModel>`.
- `ICartService.AddAsync(int userId, int productId, int quantity, CancellationToken cancellationToken) -> Task<CartOperationResult>`.
- `ICartService.UpdateAsync(int userId, int cartItemId, int quantity, CancellationToken cancellationToken) -> Task<CartOperationResult>`.
- `ICartService.RemoveAsync(int userId, int cartItemId, CancellationToken cancellationToken) -> Task<CartOperationResult>`.
- `ICartService.ClearAsync(int userId, CancellationToken cancellationToken) -> Task`.
- `CartOperationResult`: explicit success/not-found/invalid-quantity outcome and resulting item count; no exception is silently converted to success.
- `CartController.Index()` GET; `Add(AddCartItemViewModel model)` POST; `Update(UpdateCartItemViewModel model)` POST; `Remove(int id)` POST; `Clear()` POST. Mutations derive `userId` from claims, never from the form.
- `CartViewModel` contains owned item rows, item count, and a server-calculated decimal subtotal.

- [ ] Add `CartViewModelTests` first: quantity below 1 or above 99 is invalid; valid boundary values 1 and 99 are accepted. Confirm the new cases fail, then implement the cart service using existing `CartItems` and `Products`; merge repeated product additions and enforce quantity 1–99.
- [ ] Implement the authenticated Cart routes and enforce `CartItem.UserId == current user` on every read/mutation.
- [ ] Change the product detail add request so an unauthenticated visitor is navigated to Login with product/quantity intent; after successful login, submit that intent once to `Cart/Add`. Validate the intent server-side and prevent replay on a normal refresh.
- [ ] Connect Buy Now to the Checkout route introduced in phase 3; until then, do not point it to a nonexistent action.
- [ ] Replace or retire the disconnected `_CartPartial` behavior; audit every `Url.Action`, form target, and `fetch` URL in the listed views against actual controller actions.
- [ ] Run the project build; expected: build succeeds and no route points to an unimplemented action.
- [ ] Read-only checks: GET `/Cart` while signed out redirects to Login; GET `/Cart` for an authenticated test identity renders the Cart view once an approved test identity/database exists.
- [ ] **Blocked until isolated test DB approval:** add/merge/update/remove/clear items, verify totals persist, and verify another user's item cannot be modified.

## Phase 3: Checkout

**Files:** new Checkout controller, `CheckoutViewModel`, `OrderConfirmationViewModel`, and Checkout views; modify `Views/Product/Details.cshtml`, `Views/Shared/_CartPartial.cshtml`, and `Views/Shared/_FooterPartial.cshtml` only for confirmed routes.
**Depends on:** Phases 1–2 and the existing `Orders`/`OrderDetails` schema.

**Interfaces:**

- `CheckoutController.Index()` GET.
- `CheckoutController.BuyNow(int productId, int quantity)` POST.
- `CheckoutController.PlaceOrder(CheckoutViewModel model)` POST.
- `CheckoutController.Confirmation(int id)` GET, scoped to the signed-in owner.
- `CheckoutViewModel`: recipient name, phone, address, notes, and an optional buy-now product/quantity; no posted price or total.

- [ ] Require authentication before Buy Now or checkout; extend `LoginViewModel`/`ContinueAction.cshtml` to preserve a validated `BuyNow` intent and POST it once to `Checkout/BuyNow` after sign-in.
- [ ] Add `CheckoutViewModelTests` first: missing recipient name/phone/address and out-of-range field lengths are invalid. Confirm the new cases fail, then implement the view-model contract. The unit test does not prove that persisted prices are server-derived; the order integration test remains blocked.
- [ ] Read the user's cart or the requested product and calculate all prices/totals from current database Product rows.
- [ ] Create one Order and its OrderDetails from a snapshot of product name, unit price, and quantity; save the order and clear the purchased cart as one consistent operation.
- [ ] Prevent empty-cart checkout and reject invalid/missing products or quantities; use POST/redirect/GET for order placement.
- [ ] Run the project build; expected: build succeeds.
- [ ] Read-only checks: GET `/Checkout` redirects signed-out visitors to Login; GET `/Checkout/Confirmation/{id}` does not disclose an order owned by another user.
- [ ] **Blocked until isolated test DB approval:** place an order, confirm totals and line snapshots, confirm cart clearing, test repeat submission, and verify that no client-submitted amount affects the order.

## Phase 4: Profile

**Files:** new Profile controller, view models, and views; modify `Views/Shared/_AuthPartial.cshtml` only as needed for real Profile routes.
**Depends on:** Phase 1 for identity; Phase 3 for owned order history/details.

**Interfaces:**

- `ProfileController.Index()` GET and `ProfileController.Index(ProfileViewModel model)` POST.
- `ProfileController.Orders()` GET.
- `ProfileController.OrderDetails(int id)` GET.
- Profile and order queries use the authenticated `UserId` claim; no user ID is accepted as authority from a form/query string.

- [ ] Implement owner-scoped profile read/update using existing `FullName`, `Email`, `Phone`, and `Address`; preserve unique-email behavior and do not add schema. Never render a user's Password in profile/admin views.
- [ ] Add `ProfileViewModelTests` first: required/length constraints reject invalid updates. Confirm the new cases fail, then implement profile validation.
- [ ] Implement the current user's order list/details and return NotFound for an order that is not owned by that identity.
- [ ] Run the project build; expected: build succeeds.
- [ ] Read-only checks: GET `/Profile` and `/Profile/Orders` require authentication and render the correct views for an authorized test identity.
- [ ] **Blocked until isolated test DB approval:** update a profile, verify validation/duplicate-email handling, and attempt cross-user order/profile access with persisted records.

## Phase 5: Admin

**Files:** new Admin controller, admin view models/views; modify `Program.cs`, `Models/User.cs`, `Data/MysteryBoxDbContext.cs`, and `Views/Shared/_AuthPartial.cshtml`; migration artifacts only after separate schema/migration approval.
**Depends on:** Phase 1 identity/role claims and separate approval/application of the User state/FK migration.

**Interfaces:**

- `AdminController.Index()` GET; `AdminController.Users()` GET; `AdminController.UserDetails(int id)` GET; `AdminController.SetStatus(int id, bool isActive)` POST; `AdminController.DeleteUser(int id)` POST; `AdminController.LoginLogs()` GET.
- Every action requires the Admin role; status/deletion mutations are POST actions. No physical-delete action exists.

- [ ] Add `AdminAuthorizationTests` first: an identity without the Admin role is denied and an Admin identity is authorized. Confirm the test fails before applying `[Authorize(Roles = "Admin")]` to Admin actions; this test must not instantiate the SQL context.
- [ ] Add the Admin role guard and account/log read views. Remove the existing Admin Products/Orders links because those actions are not part of this approved scope.
- [ ] Lock/unlock with `IsActive`; a deleted account cannot be reactivated. Soft-delete with `IsDeleted = true`; retain User, Orders, and LoginLogs rows.
- [ ] Propose the migration changes only after schema authorization: add `Users.IsActive BIT NOT NULL DEFAULT 1`, `Users.IsDeleted BIT NOT NULL DEFAULT 0`; change `User -> Orders` and `User -> CartItems` from Cascade to Restrict/NoAction; retain nullable `LoginLogs.UserId` with SetNull.
- [ ] Before any approved migration generation, run `dotnet ef migrations list --project .\Vulnerable\MysteryBoxStore.Vulnerable.csproj --context MysteryBoxDbContext` and `dotnet ef migrations has-pending-model-changes --project .\Vulnerable\MysteryBoxStore.Vulnerable.csproj --context MysteryBoxDbContext`; resolve the existing model/snapshot discrepancy before proposing `AddUserAccountStatusAndSoftDelete`. Inspect generated operations for unintended drop/delete behavior. Applying the migration remains a distinct permission.
- [ ] Run the project build; expected: build succeeds. Read-only checks: non-admin requests receive 403/AccessDenied; Admin GET pages render without writing.
- [ ] **Blocked until schema and isolated test DB approvals:** apply the migration, lock/unlock/delete accounts, and verify preserved Orders/LoginLogs and existing-cookie behavior.

## Cross-Phase Verification and Explicitly Blocked Tests

| Verification | Expected result | Permission status |
|---|---|---|
| `dotnet build .\Vulnerable\MysteryBoxStore.Vulnerable.csproj` after each approved phase | Build succeeds; no Secure files or EF package versions changed | Allowed after phase approval |
| GET `/`, `/Product`, `/Account/Register`, `/Account/Login` | 200 in Development when the app can read its configured database | Read-only smoke test |
| GET `/Cart`, `/Checkout`, `/Profile`, `/Admin` while signed out | Redirect to Login or return the documented authorization status | Read-only smoke test |
| POST registration/login/cart/profile/checkout/Admin mutations | Expected workflow result and persisted data | **Blocked** until isolated test DB is separately approved |
| `dotnet ef migrations add` / `database update` / seeding | No operation is run under this plan | **Blocked** until separate schema and migration approval |
| `dotnet test .\Vulnerable.Tests\MysteryBoxStore.Vulnerable.Tests.csproj` | Pure validation/authorization tests pass without a database provider or persistent writes | Allowed after phase approval |
| Browser checks at 375, 768, 1024 px and desktop | Shared shell, forms, cart and order pages remain usable; no navbar overlap | After implementation/phase approval |
| Full account-to-order smoke flow | Register → login → add/continue cart → checkout → profile order history | **Blocked** until isolated test DB is approved |

## Approval Gates and Open Items

- The Account phase cannot exercise the approved `IsActive`/`IsDeleted` login rules against the current SQL schema until the two-column migration is separately approved and applied.
- Admin mutation behavior likewise remains blocked by that schema gate.
- Store write-path testing needs a separately approved, isolated test database and connection setting; the configured commerce database must remain untouched by tests.
- The store POST endpoints deliberately remain without generated Antiforgery tokens or validation as requested. CSRF demonstrations use separate Security Lab endpoints and lab-only state; no store endpoint is used as the CSRF test target.
- The selected cookie attributes are part of the Vulnerable design, not an instruction to strengthen defaults. `SameSite=None` is commonly rejected by modern browsers unless `Secure` is also set, while the experiment requires HTTP localhost with `Secure=false`; browser behavior can therefore prevent the cookie from being stored or sent cross-site. Do not bypass browser policy. Record actual behavior; test only on local loopback and use the Security Lab fake identity for browser demonstrations. The authentication cookie's finite lifetime value is to be selected before code implementation.
- Browser cookie verification must inspect the actual response/storage/send behavior for `HttpOnly=false`, `Secure=false`, conditional `SameSite=None`, finite expiry, and logout deletion. Modern browsers may reject `SameSite=None` without `Secure` or block third-party cookies; report that as a browser limitation rather than weakening browser settings or exposing the site externally.
- No task authorizes a commit, deployment, database connection-string change, package upgrade, or work on `Secure`.
