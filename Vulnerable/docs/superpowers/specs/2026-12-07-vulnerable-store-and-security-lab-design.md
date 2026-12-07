# MysteryBoxStore Vulnerable and Security Lab Design

## Intent

Complete the Vulnerable store as a local teaching baseline for the thesis
comparison. Store workflows should operate independently from Security Lab
demonstrations. Lab examples use fake data, are reachable only in Development
from loopback, and must not read or write commerce records.

## Current state

- The project is `Vulnerable` under the repository root. It targets `net10.0`
  and references EF Core Design and SQL Server `10.0.12`.
- The existing controllers implement Home and Product browsing. Product
  listing already supports search, category filtering, sorting, and
  pagination.
- Models and the applied `InitialCreate` schema already contain Users,
  Products, Categories, CartItems, Orders, OrderDetails, and LoginLogs.
- Read-only inspection of the configured local database found those seven
  tables, two users, six products, four categories, and no cart, order, or
  login-log rows. `InitialCreate` is recorded as applied.
- User has FullName, Email, Password, Phone, Address, CreatedAt, and IsAdmin;
  email already has a unique index. There are no `IsActive` or `IsDeleted`
  fields.
- CartItem, Order, OrderDetail, and LoginLog have the fields required for the
  requested store workflows.
- Account, Cart, Checkout, Profile, Admin, and Security Lab controllers and
  their feature views do not currently exist. Existing shared navigation and
  product-detail UI contains links/actions to these absent endpoints.
- The existing source seeds plaintext demo passwords. Product details also
  interpolate product values into JavaScript string literals. No SQL
  construction, authentication middleware, login action, session setup, or
  antiforgery enforcement was found.
- The applied migration and snapshot identify EF Core
  `10.0.0-preview.5.25277.114`; this differs from the current `10.0.12`
  package references. Do not edit the existing migration. Recheck model
  consistency before designing any new migration.

## Goals

- Implement working account, cart, checkout, profile, and admin workflows in
  the agreed six phases.
- Preserve the shared MysteryBox visual system and local product images.
- Keep Security Lab routes and fake test state separate from commerce
  controllers, database records, and workflows.
- Make lab routes unavailable outside Development and local loopback.
- Give each lab a clear input, an observable result, and an explanation, while
  keeping test state disposable.
- Preserve a clean path for a future Secure project to provide equivalent
  store features and a corresponding patched lab without editing that project
  in this work.

## Non-goals

- No changes to `Secure`.
- No database reset, migration application, seeder execution, or test-data
  writes to the configured commerce database without explicit permission.
- No real payment, shipping, email, public deployment, or external lab
  dependency.
- No changes to the existing `DefaultConnection`.

## Anti-goals

- Do not let a lab exercise mutate Users, Products, CartItems, Orders,
  OrderDetails, or LoginLogs.
- Do not expose Security Lab outside localhost/Development.
- Do not silently remove the existing Vulnerable baseline characteristics
  without discussing their intended scope.
- Do not let missing routes remain behind visible navigation or product
  actions once their corresponding phase is approved.

## Approaches considered

1. Put all demonstrations in ordinary commerce endpoints. This is closest to
   an undivided vulnerable app, but it couples lab inputs and state to real
   account/order data and conflicts with the user's isolation requirement.
2. Keep store features in the existing MVC application and place security
   demonstrations under a separate `SecurityLab` area, gated to Development
   and loopback. Use fake, disposable lab state and a separately authorized
   lab data store for any database-backed exercise. This is the selected
   approach: it isolates lab effects and keeps the future Secure comparison
   straightforward.
3. Create a separate lab project. This would create a second application and
   exceed the requested project boundary.

## Proposed project organization

Keep the current MVC structure for commerce features:

- `Controllers/AccountController.cs`, `CartController.cs`,
  `CheckoutController.cs`, `ProfileController.cs`, and `AdminController.cs`
- Strongly named request/view models under `Models/ViewModels/`
- Feature views under `Views/Account/`, `Views/Cart/`, `Views/Checkout/`,
  `Views/Profile/`, and `Views/Admin/`
- Reuse `MysteryBoxDbContext`, `User`, `CartItem`, `Order`, `OrderDetail`,
  and `LoginLog`; do not duplicate entities or controllers.

Place lab functionality in an MVC area:

- `Areas/SecurityLab/Controllers/SecurityLabController.cs`
- `Areas/SecurityLab/Views/SecurityLab/Index.cshtml`
- One view per exercise under `Areas/SecurityLab/Views/SecurityLab/`
- Lab-only fake data/provider code under `SecurityLab/`, with a separate
  `SecurityLabDbContext`; never inject the commerce `MysteryBoxDbContext`
  into lab actions.
- Add an explicit area route for `/SecurityLab` and a shared local-only
  Development guard for all area actions. Accept both IPv4 and IPv6 loopback
  addresses using the platform loopback check.
- Give the lab its own navigation entry that is visible only in Development.

The shared `_Layout` remains responsible for the established colors,
typography, navbar, footer, and responsive shell. Feature pages reuse these
components rather than defining separate layouts.

## Proposed route map

### Store routes

| Route | Controller/action | Purpose |
|---|---|---|
| `/` | `HomeController.Index` | Home and featured products |
| `/Product` | `ProductController.Index` | Search, category, sort, pagination |
| `/Product/Details/{id}` | `ProductController.Details` | Product detail and add/buy actions |
| `/Account/Register` | `AccountController.Register` GET/POST | Register and report duplicate email |
| `/Account/Login` | `AccountController.Login` GET/POST | Sign-in and validation messages |
| `/Account/Logout` | `AccountController.Logout` POST | Sign-out |
| `/Cart` | `CartController.Index` | Current user's cart |
| `/Cart/Add` | `CartController.Add` POST | Add product and quantity |
| `/Cart/Update` | `CartController.Update` POST | Update quantity |
| `/Cart/Remove` | `CartController.Remove` POST | Remove one item |
| `/Cart/Clear` | `CartController.Clear` POST | Clear current user's cart |
| `/Checkout` | `CheckoutController.Index` GET | Recipient details and order summary |
| `/Checkout/BuyNow` | `CheckoutController.BuyNow` POST | Start checkout from product detail |
| `/Checkout/PlaceOrder` | `CheckoutController.PlaceOrder` POST | Create illustrative order |
| `/Checkout/Confirmation/{id}` | `CheckoutController.Confirmation` GET | Show created order |
| `/Profile` | `ProfileController.Index` GET/POST | View and update current profile |
| `/Profile/Orders` | `ProfileController.Orders` | Current user's order history |
| `/Profile/Orders/{id}` | `ProfileController.OrderDetails` | One owned order |
| `/Admin` | `AdminController.Index` | Admin overview |
| `/Admin/Users` | `AdminController.Users` | Account list |
| `/Admin/Users/{id}` | `AdminController.UserDetails` | Account details |
| `/Admin/Users/{id}/Status` | `AdminController.SetStatus` POST | Activate/deactivate account |
| `/Admin/Users/{id}/Delete` | `AdminController.DeleteUser` POST | Apply defined account deletion rule |
| `/Admin/LoginLogs` | `AdminController.LoginLogs` | Login log review |

All cart, checkout, profile, and admin queries are scoped to the current
authenticated identity or admin authorization as appropriate. Return-to-store
navigation after sign-in preserves the user's intended add-to-cart action.
POST/redirect/GET is used for order creation. Existing UI links are updated
only alongside the phase that implements their real destination.

### Security Lab routes

| Route | Action/view | Isolated observation |
|---|---|---|
| `/SecurityLab` | `Index` | Lab index, boundaries, and available exercises |
| `/SecurityLab/SqlInjection` | `SqlInjection` GET/POST | Query behavior against fake lab records only |
| `/SecurityLab/Xss` | `Xss` GET/POST | Rendering behavior for a submitted lab-only value |
| `/SecurityLab/Csrf` | `Csrf` GET/POST | A lab-only in-memory state change and request validation result |
| `/SecurityLab/BruteForce` | `BruteForce` GET/POST | Attempt counter against a fake lab account |
| `/SecurityLab/CookiesSession` | `CookiesSession` GET/POST | Lab-specific cookie/session observations |
| `/SecurityLab/Transport` | `Transport` GET | Local request-scheme and transport observations |

The experiments use explicit labels, fake values, and disposable state. The
SQL exercise uses only the separately configured local
`MysteryBoxStore_SecurityLab` database and its own context. It must never use
`DefaultConnection`. The proposed SQLi fixture is a small `LabRecords` table
with synthetic `Id`, `Name`, `Category`, and `Description` fields; no user,
password, product, or order data is copied from the store.

The XSS and CSRF exercises use lab-only inputs/state. Any persisted lab state
uses only the lab database; no exercise writes to product/user/order records.
The brute-force and cookie/session demonstrations use fake identities and
must not weaken or mutate the account store merely to demonstrate a result.
Every lab page shows its test input, the action to perform, the observation,
and a short explanation. Do not claim a vulnerability exercise is verified
until the isolated fixture and boundary behavior are tested.

## Database impact and approval gate

- Current existing schema supports the requested store functions except
  account status and soft deletion.
- Admin lock/unlock requires `Users.IsActive BIT NOT NULL DEFAULT 1`.
  Existing accounts should remain active.
- Admin soft-delete requires `Users.IsDeleted BIT NOT NULL DEFAULT 0`.
  Existing accounts should remain undeleted. Login rejects deleted accounts.
- Account deletion is soft only: mark `IsDeleted = true`; do not physically
  delete the User row, orders, login logs, or other dependent records. Keep
  `IsActive` as a separate lock/unlock state. An already-issued authentication
  cookie remains valid until it expires after soft deletion; requests do not
  revalidate `IsDeleted`.
- The current `User -> Orders` and `User -> CartItems` foreign keys use
  cascade-delete. The proposed schema migration changes these relationships
  to `Restrict`/`NoAction` so a future physical delete cannot cascade through
  commerce records. `LoginLogs.UserId` remains nullable with `SetNull`, which
  preserves log rows if a user reference is ever removed.
- These two User columns and the foreign-key behavior changes require a new
  migration. The design approval does not authorize creating or applying it.
  Do not generate or apply it until explicit implementation/schema approval.
- Use a separate `SecurityLabDbContext` and a
  `SecurityLabConnection` setting for a local `MysteryBoxStore_SecurityLab`
  database. The approved design does not authorize adding configuration,
  creating the database, creating tables, migrating, or seeding. Each is a
  separate later approval.
- No other commerce table or column is currently justified.

## Six implementation phases

1. **Account** — registration, unique-email handling, login/logout, role
   identity, login logging, validation, and continuation of a pending cart
   action after sign-in. Build and verify Account routes before moving on.
2. **Cart** — user-scoped view, add/update/remove/clear, totals, login gate,
   and real navigation from product details. Build and verify Cart routes.
3. **Checkout** — buy-now, recipient form, order and order-detail creation,
   confirmation, and cart completion behavior. No payment or shipping
   integration. Build and verify Checkout routes.
4. **Profile** — profile read/update and current-user order history/details.
   Build and verify Profile routes.
5. **Admin** — admin-only account list/details, lock/unlock, soft-delete, and
   login logs. Never physically delete a User. The `IsActive`/`IsDeleted` and
   foreign-key migration is a hard, separately approved gate before these
   database-backed actions can be completed.
6. **Security Lab and whole-site verification** — add the isolated area,
   Development + IPv4/IPv6 loopback guard, separate lab context/configuration,
   fake exercises, explanatory lab pages, and Vulnerable README
   documentation. Database/configuration/migration/seed work for the lab is
   separately approved step-by-step. Verify routes, responsive layout, and
   isolation between store and lab.

Each phase is separately approved before implementation; finishing a phase
does not authorize starting the next one.

## Verification and data-write policy

- Every approved phase: build, inspect route/view links, and run tests that
  do not write to either database until the relevant test environment is
  explicitly approved.
- Never use `MysteryBoxStore_Vulnerable` for state-changing tests or lab
  exercises. Before a separate test/lab database is authorized and provisioned,
  stop any test that could INSERT, UPDATE, DELETE, migrate, or seed data.
- A disposable fixture is permitted only if it does not persist data to a
  database. Any test that writes to SQL Server requires explicit approval for
  that separate test database first.
- Security Lab verification must demonstrate that its state is isolated from
  the commerce database and that routes reject non-Development and
  non-loopback requests (including checking both address families). Do not use
  external hosts or public deployments.
- Before any new migration, verify model/snapshot consistency and inspect the
  generated migration for unintended schema or data removal. Applying it
  remains a separate explicit permission.
- Do not claim a vulnerability exercise works until its route, isolated test
  data, observable result, and boundary behavior have been verified.

## Decisions already made

- ASP.NET Core MVC, EF Core, SQL Server, and the existing shared layout remain
  in use.
- Only `Vulnerable` is in scope; `Secure` is not to be edited.
- Security Lab is a separate MVC area, Development + loopback only, with fake
  data and a separate local database/configuration. It cannot access commerce
  records.
- `Users.IsActive` and `Users.IsDeleted` are approved design requirements,
  with defaults true and false respectively; schema/code changes and migration
  generation/application remain unapproved.
- Locking sets `IsActive = false`; unlocking sets it true for non-deleted
  accounts. Authentication checks `IsActive` and `IsDeleted` at login. The
  authentication cookie is deliberately not revalidated against `IsActive`
  on later requests, so a previously issued cookie can remain valid after an
  admin lock. It is also not revalidated against `IsDeleted`; a cookie issued
  before soft deletion remains valid until it expires.
- Deletion is soft-only (`IsDeleted = true`), preserving Orders and LoginLogs;
  physical deletion is not an Admin operation.
- The SQL lab database/configuration is approved as a design direction only.
  Creation, configuration changes, schema/migrations, and seeding require
  separate explicit approval.
- Store database writes, state-changing tests, migrations, and seed operations
  remain prohibited until separately authorized.

## Open decisions for implementation approval

- Confirm whether/when to authorize separate lab/test database configuration,
  creation, schema, and seed steps. Until authorized, SQL-backed lab
  execution and state-changing verification remain blocked.
