# MysteryBox Store Vulnerable Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement complete MysteryBox Store Vulnerable version - an ASP.NET Core MVC e-commerce site for mystery boxes with intentional security vulnerabilities for educational purposes.

**Architecture:** ASP.NET Core MVC with Entity Framework Core, SQL Server, Razor Views. Traditional server-rendered MVC pattern with shared Design System (CSS Variables + Component CSS). Two projects (Vulnerable/Secure) share identical frontend assets via linked wwwroot folder.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core, SQL Server, Bootstrap 5 (existing), jQuery (existing), Heroicons SVG, Google Fonts (Rubik + Nunito Sans)

**Spec:** Requirements from user prompt (sections 1-10)

## Global Constraints

- Target Framework: net10.0 (from existing csproj)
- Nullable: enable, ImplicitUsings: enable
- Must use existing Bootstrap 5 and jQuery from wwwroot/lib
- Design System: Vibrant & Block-based (Primary: Emerald #059669, Accent: Orange #EA580C)
- Typography: Rubik (headings), Nunito Sans (body), JetBrains Mono (prices)
- CSS Variables for all design tokens (colors, spacing, radius, shadows, transitions)
- Responsive: 375px, 768px, 1024px, 1440px breakpoints
- Accessibility: 4.5:1 contrast, focus-visible, prefers-reduced-motion, ARIA labels
- No emoji icons - use Heroicons SVG
- Vulnerable version runs on HTTP only (no HTTPS redirection)
- 7 intentional vulnerabilities: HTTP, SQLi, XSS, CSRF, Brute-force, Plaintext passwords, Insecure cookies
- Shared wwwroot between Vulnerable and Secure projects

## Review Focus

1. **SQL Injection in Login** - Raw string concatenation in login query allows authentication bypass; test with `' OR '1'='1`
2. **XSS in Profile Display** - User-controlled name rendered without encoding; test with `<script>alert(1)</script>`
3. **CSRF on Profile Update** - Missing antiforgery token on POST to update profile; test with forged form
4. **Brute-force Login** - No rate limiting or account lockout; test with 100+ failed attempts
5. **Plaintext Passwords** - Passwords stored as raw text in database; verify with direct DB query
6. **Insecure Cookies** - Session cookies missing HttpOnly, Secure, SameSite; verify with DevTools
7. **HTTP Only** - No HTTPS enforcement; verify all traffic unencrypted

---

### Task 1: Database Context and Entity Models

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Data/MysteryBoxDbContext.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/User.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/Product.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/Category.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/CartItem.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/Order.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/OrderDetail.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/LoginLog.cs`

**Interfaces:**
- Consumes: None (foundation)
- Produces: DbContext with DbSet<T> for all entities, entity classes with navigation properties

- [ ] **Step 1: Create Category model**
```csharp
public class Category { public int Id { get; set; } public string Name { get; set; } public string Icon { get; set; } public string Color { get; set; } public ICollection<Product> Products { get; set; } }
```

- [ ] **Step 2: Create Product model**
```csharp
public class Product { public int Id { get; set; } public string Name { get; set; } public string Description { get; set; } public decimal Price { get; set; } public string ImageUrl { get; set; } public int CategoryId { get; set; } public Category Category { get; set; } public ICollection<CartItem> CartItems { get; set; } public ICollection<OrderDetail> OrderDetails { get; set; } }
```

- [ ] **Step 3: Create User model (plaintext password)**
```csharp
public class User { public int Id { get; set; } public string FullName { get; set; } public string Email { get; set; } public string Password { get; set; } // PLAINTEXT - VULNERABLE public string Phone { get; set; } public string Address { get; set; } public DateTime CreatedAt { get; set; } public ICollection<Order> Orders { get; set; } public ICollection<CartItem> CartItems { get; set; } public ICollection<LoginLog> LoginLogs { get; set; } }
```

- [ ] **Step 4: Create CartItem model**
```csharp
public class CartItem { public int Id { get; set; } public int UserId { get; set; } public User User { get; set; } public int ProductId { get; set; } public Product Product { get; set; } public int Quantity { get; set; } }
```

- [ ] **Step 5: Create Order model**
```csharp
public class Order { public int Id { get; set; } public string OrderCode { get; set; } public int UserId { get; set; } public User User { get; set; } public string RecipientName { get; set; } public string RecipientPhone { get; set; } public string RecipientAddress { get; set; } public string Notes { get; set; } public decimal TotalAmount { get; set; } public DateTime CreatedAt { get; set; } public ICollection<OrderDetail> OrderDetails { get; set; } }
```

- [ ] **Step 6: Create OrderDetail model**
```csharp
public class OrderDetail { public int Id { get; set; } public int OrderId { get; set; } public Order Order { get; set; } public int ProductId { get; set; } public Product Product { get; set; } public string ProductName { get; set; } // snapshot at purchase time public decimal UnitPrice { get; set; } public int Quantity { get; set; } }
```

- [ ] **Step 7: Create LoginLog model**
```csharp
public class LoginLog { public int Id { get; set; } public int? UserId { get; set; } public User User { get; set; } public string EmailAttempted { get; set; } public string IpAddress { get; set; } public string UserAgent { get; set; } public bool IsSuccess { get; set; } public DateTime AttemptedAt { get; set; } }
```

- [ ] **Step 8: Create MysteryBoxDbContext with all DbSets and configuration**
```csharp
public class MysteryBoxDbContext : DbContext {
    public DbSet<User> Users { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<CartItem> CartItems { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderDetail> OrderDetails { get; set; }
    public DbSet<LoginLog> LoginLogs { get; set; }
    
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) 
        => optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=MysteryBoxStore_Vulnerable;Trusted_Connection=True;");
    
    protected override void OnModelCreating(ModelBuilder modelBuilder) { /* seed data, relationships */ }
}
```

- [ ] **Step 9: Add connection string to appsettings.json**
- [ ] **Step 10: Run initial migration and update database**
```bash
dotnet ef migrations add InitialCreate --project MysteryBoxStore.Vulnerable
dotnet ef database update --project MysteryBoxStore.Vulnerable
```
- [ ] **Step 11: Verify database created with seed data (4 categories, 6 products, 1 admin user)**

---

### Task 2: Design System - CSS Variables and Base Styles

**Files:**
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/design-tokens.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/buttons.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/cards.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/forms.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/navbar.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/badges.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/modals.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/toasts.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/components/tables.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/home.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/products.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/auth.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/cart.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/checkout.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/profile.css`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/css/pages/admin.css`
- Modify: `MysteryBoxStore.Vulnerable/wwwroot/css/site.css` (import all component CSS)

**Interfaces:**
- Consumes: None (design foundation)
- Produces: Complete design system with CSS variables, component styles, page styles

- [ ] **Step 1: Create design-tokens.css with all CSS variables (light + dark mode)**
- [ ] **Step 2: Create buttons.css - Primary, Secondary, Ghost, Destructive variants with hover/focus/active/disabled/loading states**
- [ ] **Step 3: Create cards.css - Product card, Feature card, Stats card with hover lift**
- [ ] **Step 4: Create forms.css - Input, Select, Textarea with label, error, success, disabled states; password toggle**
- [ ] **Step 5: Create navbar.css - Sticky top, mobile drawer, user dropdown, active states**
- [ ] **Step 6: Create badges.css - Category badges (Gaming/Tech/Stationery/Collectibles), Status badges**
- [ ] **Step 7: Create modals.css - Centered modal, bottom sheet (mobile), animations respecting prefers-reduced-motion**
- [ ] **Step 8: Create toasts.css - Success/Error/Info variants, auto-dismiss, aria-live**
- [ ] **Step 9: Create tables.css - Admin data tables with sortable headers, pagination**
- [ ] **Step 10: Create page-specific CSS files for each page**
- [ ] **Step 11: Update site.css to import all component CSS in correct order**
- [ ] **Step 12: Add Google Fonts import (Rubik + Nunito Sans) to design-tokens.css**
- [ ] **Step 13: Add Heroicons SVG inline or as sprite sheet**

---

### Task 3: Shared Layout and Partial Views

**Files:**
- Modify: `MysteryBoxStore.Vulnerable/Views/Shared/_Layout.cshtml` (complete redesign)
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_Navbar.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_Footer.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_FlashMessages.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_ProductCard.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_CategoryCard.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_Pagination.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_Sidebar.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Shared/_HeroIcons.cshtml` (SVG sprite)

**Interfaces:**
- Consumes: Design System CSS, User session (for navbar user menu)
- Produces: Complete layout shell with all partials reusable across pages

- [ ] **Step 1: Create _HeroIcons.cshtml with all needed SVG symbols (Heroicons outline)**
- [ ] **Step 2: Create _Navbar.cshtml - Logo, nav links, user dropdown (avatar, profile, logout), mobile hamburger**
- [ ] **Step 3: Create _Footer.cshtml - Links, social icons, copyright**
- [ ] **Step 4: Create _FlashMessages.cshtml - TempData-based toast rendering with aria-live**
- [ ] **Step 5: Create _ProductCard.cshtml - Image, category badge, title, price, "Mua ngay"/"Thêm vào giỏ"/"Chi tiết" buttons**
- [ ] **Step 6: Create _CategoryCard.cshtml - Icon, name, product count, link to filtered products**
- [ ] **Step 7: Create _Pagination.cshtml - Prev/Next, page numbers, ellipsis**
- [ ] **Step 8: Create _Sidebar.cshtml - Collapsible filter sidebar for products page**
- [ ] **Step 9: Update _Layout.cshtml - Include all partials, design-tokens.css, Google Fonts, meta tags, nonce for CSP (future)**
- [ ] **Step 10: Update _ViewImports.cshtml to add common namespaces**

---

### Task 4: JavaScript Modules

**Files:**
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/navbar.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/password-toggle.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/toast.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/modal.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/dropdown.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/components/cart.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/utils/api.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/utils/dom.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/home.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/products.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/auth.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/cart.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/checkout.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/profile.js`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/admin.js`
- Modify: `MysteryBoxStore.Vulnerable/wwwroot/js/site.js` (import and init all modules)

**Interfaces:**
- Consumes: DOM elements, API endpoints, TempData for toasts
- Produces: Interactive behaviors - mobile menu, dropdowns, cart updates, form validation, toast system

- [ ] **Step 1: Create api.js - fetch wrapper with antiforgery token header (for Secure later), error handling**
- [ ] **Step 2: Create dom.js - helpers: $(), $$, delegate(), on(), off(), closest(), createElement()**
- [ ] **Step 3: Create navbar.js - mobile menu toggle, sticky shadow on scroll, dropdown outside click close**
- [ ] **Step 4: Create password-toggle.js - show/hide password for all type="password" inputs with toggle button**
- [ ] **Step 5: Create toast.js - showSuccess(), showError(), showInfo() with auto-dismiss, stacking**
- [ ] **Step 6: Create modal.js - open/close, focus trap, ESC key, backdrop click, animation**
- [ ] **Step 6: Create dropdown.js - user menu, outside click close, keyboard navigation**
- [ ] **Step 7: Create cart.js - add/update/remove quantity, sync with server, update badge count**
- [ ] **Step 8: Create page-specific JS modules**
- [ ] **Step 9: Update site.js as entry point - init all components on DOMContentLoaded**

---

### Task 5: Home Page (HomeController + Views)

**Files:**
- Modify: `MysteryBoxStore.Vulnerable/Controllers/HomeController.cs` (add ViewModel, product data)
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/HomeViewModel.cs`
- Modify: `MysteryBoxStore.Vulnerable/Views/Home/Index.cshtml` (complete hero, categories, featured products)

**Interfaces:**
- Consumes: MysteryBoxDbContext (Products, Categories), Design System partials
- Produces: Home page with hero, category grid, featured product grid

- [ ] **Step 1: Create HomeViewModel with FeaturedProducts, Categories, HeroContent**
- [ ] **Step 2: Update HomeController.Index() to load 4 categories + 6 featured products from DB**
- [ ] **Step 3: Create Index.cshtml with Hero section (headline, subtext, CTA, 3D box illustration placeholder)**
- [ ] **Step 4: Add Category grid using _CategoryCard partial**
- [ ] **Step 5: Add Featured Products grid using _ProductCard partial**
- [ ] **Step 6: Add Trust signals section**
- [ ] **Step 7: Add home.js for hero animations (respect prefers-reduced-motion)**

---

### Task 6: Products Listing Page (ProductController + Views)

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Controllers/ProductController.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/ProductViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Product/Index.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Product/Detail.cshtml`

**Interfaces:**
- Consumes: MysteryBoxDbContext (Products, Categories), Cart service
- Produces: Product listing with sidebar filters, product detail page

- [ ] **Step 1: Create ProductController with Index(category, sort, page) and Detail(id) actions**
- [ ] **Step 2: Create ProductViewModel with Products, Categories, CurrentCategory, SortOption, Pagination**
- [ ] **Step 3: Create Index.cshtml - Sidebar (_Sidebar partial) + Product Grid (_ProductCard partial) + Pagination**
- [ ] **Step 4: Create Detail.cshtml - Product image, name, price, description, quantity selector, "Thêm vào giỏ"/"Mua ngay"**
- [ ] **Step 5: Implement filter by category, sort by price/name/newest in controller**
- [ ] **Step 6: Add products.js for client-side filter/sort without reload (optional enhancement)**

---

### Task 7: Authentication - Register and Login (AccountController + Views)

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Controllers/AccountController.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/RegisterViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/LoginViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Account/Register.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Account/Login.cshtml`

**Interfaces:**
- Consumes: MysteryBoxDbContext (Users), Session/Cookie auth (VULNERABLE: plaintext, no rate limit, SQLi)
- Produces: Register and Login pages with intentional vulnerabilities

- [ ] **Step 1: Create RegisterViewModel (FullName, Email, Password, ConfirmPassword) with validation attributes**
- [ ] **Step 2: Create LoginViewModel (Email, Password, RememberMe, ReturnUrl) with validation**
- [ ] **Step 3: Create AccountController with Register GET/POST, Login GET/POST, Logout POST**
- [ ] **Step 4: Implement Register POST - VULNERABLE: Check email exists, INSERT with plaintext password**
- [ ] **Step 5: Implement Login POST - VULNERABLE #2: SQL Injection via string concatenation**
```csharp
// VULNERABLE CODE:
var sql = $"SELECT * FROM Users WHERE Email = '{model.Email}' AND Password = '{model.Password}'";
var user = _context.Users.FromSqlRaw(sql).FirstOrDefault();
```
- [ ] **Step 6: VULNERABLE #5: No brute-force protection - allow unlimited failed attempts**
- [ ] **Step 7: VULNERABLE #6: Store plaintext password in database**
- [ ] **Step 8: VULNERABLE #7: Set auth cookie without HttpOnly, Secure, SameSite=Lax**
```csharp
Response.Cookies.Append("AuthToken", user.Id.ToString(), new CookieOptions { 
    HttpOnly = false, Secure = false, SameSite = SameSiteMode.Lax });
```
- [ ] **Step 9: Log all login attempts to LoginLogs table (success/fail, IP, UserAgent)**
- [ ] **Step 10: Create Register.cshtml and Login.cshtml with form validation, password toggle, toast feedback**
- [ ] **Step 11: Implement redirect after login to ReturnUrl or Home**
- [ ] **Step 12: Implement Logout - clear cookie, redirect to Home**

---

### Task 8: Cart Functionality (CartController + Views + Session Persistence)

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Controllers/CartController.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/CartViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Cart/Index.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Services/CartService.cs` (or use DbContext directly)

**Interfaces:**
- Consumes: MysteryBoxDbContext (CartItems, Products), User identity from cookie
- Produces: Persistent cart in SQL Server, survives login redirect

- [ ] **Step 1: Create CartController with Index, Add, UpdateQuantity, Remove, BuyNow actions**
- [ ] **Step 2: Implement Add to Cart - if not logged in, store ReturnUrl, redirect to Login with returnUrl=/Cart/Add?productId=X&quantity=Y**
- [ ] **Step 3: Implement BuyNow - similar redirect logic, but redirect to Checkout after login**
- [ ] **Step 4: After successful login, check ReturnUrl and execute pending cart/buynow action**
- [ ] **Step 5: Cart Index.cshtml - Table with product image, name, price, quantity +/-/input, line total, remove, grand total**
- [ ] **Step 6: "Tiếp tục mua hàng" button → Products page, "Tiến hành đặt hàng" → Checkout**
- [ ] **Step 7: cart.js for AJAX quantity updates, remove with confirmation toast**

---

### Task 9: Checkout and Order Placement (CheckoutController + Views)

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Controllers/CheckoutController.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/CheckoutViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Checkout/Index.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Checkout/Success.cshtml`

**Interfaces:**
- Consumes: Cart items, User profile, MysteryBoxDbContext (Orders, OrderDetails)
- Produces: Order with unique code, order details snapshot, success page

- [ ] **Step 1: Create CheckoutViewModel - Recipient info, Cart items, Total**
- [ ] **Step 2: Create CheckoutController Index GET (show form), Index POST (create order)**
- [ ] **Step 3: Generate unique OrderCode (e.g., MBX-YYYYMMDD-XXXX)**
- [ ] **Step 4: Create Order + OrderDetails (snapshot product name/price at purchase time)**
- [ ] **Step 5: Clear user's cart after successful order**
- [ ] **Step 6: Create Success.cshtml - Order code, recipient info, items, total, timestamp, buttons**
- [ ] **Step 7: Form validation - required fields, phone format**

---

### Task 10: User Profile and Order History (AccountController + Views)

**Files:**
- Modify: `MysteryBoxStore.Vulnerable/Controllers/AccountController.cs` (add Profile, Orders, OrderDetail actions)
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/ProfileViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Account/Profile.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Account/Orders.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Account/OrderDetail.cshtml`

**Interfaces:**
- Consumes: User from cookie, MysteryBoxDbContext (User, Orders, OrderDetails)
- Produces: Profile page with tabs: Info, Security, Order History

- [ ] **Step 1: Add Profile GET action - load user + orders**
- [ ] **Step 2: Add Profile POST (update info) - VULNERABLE #4: CSRF - NO antiforgery token validation**
```csharp
// VULNERABLE: Missing [ValidateAntiForgeryToken] attribute
[HttpPost]
public IActionResult UpdateProfile(ProfileViewModel model) { ... }
```
- [ ] **Step 3: VULNERABLE #3: XSS - Render FullName without encoding in Profile view**
```html
<!-- VULNERABLE: No @Html.Encode or @Model.FullName (Razor auto-encodes, so use @Html.Raw) -->
<h2>Welcome @Html.Raw(Model.FullName)</h2>
```
- [ ] **Step 4: Create Profile.cshtml with tabs - Info (editable), Security (change password placeholder), Orders (list)**
- [ ] **Step 5: Create Orders.cshtml partial - Order list with OrderCode, Date, Total, Status, "Xem chi tiết"**
- [ ] **Step 6: Create OrderDetail.cshtml - Full order info with items, prices, snapshot data**
- [ ] **Step 7: Ensure users only see their own orders (filter by UserId)**
- [ ] **Step 8: Persist profile updates to database**

---

### Task 11: Admin Panel (AdminController + Views)

**Files:**
- Create: `MysteryBoxStore.Vulnerable/Controllers/AdminController.cs`
- Create: `MysteryBoxStore.Vulnerable/Models/ViewModels/AdminViewModel.cs`
- Create: `MysteryBoxStore.Vulnerable/Views/Admin/Index.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Admin/Users.cshtml`
- Create: `MysteryBoxStore.Vulnerable/Views/Admin/LoginLogs.cshtml`
- Create: `MysteryBoxStore.Vulnerable/wwwroot/js/pages/admin.js` (table sorting, filtering)

**Interfaces:**
- Consumes: MysteryBoxDbContext (Users, LoginLogs), Admin authorization (simple role check)
- Produces: Admin dashboard with Users table and Login Logs table

- [ ] **Step 1: Add simple admin check - User with Email ending in @admin.local or IsAdmin flag**
- [ ] **Step 2: Create AdminController with Index (redirect to Users), Users, LoginLogs actions**
- [ ] **Step 3: Users.cshtml - DataTable with ID, FullName, Email, Role, CreatedAt, LastLogin, Status**
- [ ] **Step 4: LoginLogs.cshtml - DataTable with ID, Email, IP, UserAgent, Success, Timestamp**
- [ ] **Step 5: Add sorting, pagination, search/filter via admin.js**
- [ ] **Step 6: Restrict access - redirect non-admin to Home with error toast**

---

### Task 12: Program.cs Configuration and Vulnerability Setup

**Files:**
- Modify: `MysteryBoxStore.Vulnerable/Program.cs`
- Modify: `MysteryBoxStore.Vulnerable/appsettings.json`

**Interfaces:**
- Consumes: All services, DbContext, Authentication config
- Produces: Configured HTTP pipeline with intentional vulnerabilities

- [ ] **Step 1: VULNERABLE #1: Remove app.UseHttpsRedirection() - run HTTP only**
- [ ] **Step 2: Add EF Core DbContext registration with SQL Server connection string**
- [ ] **Step 3: Add Session/Cookie authentication (custom, not ASP.NET Core Identity)**
- [ ] **Step 4: VULNERABLE #7: Configure cookies without Secure, HttpOnly, SameSite=Strict**
- [ ] **Step 5: Add Antiforgery service (but selectively NOT used on vulnerable endpoints)**
- [ ] **Step 6: Add static files, routing, authorization middleware**
- [ ] **Step 7: Update appsettings.json with ConnectionStrings and any config**

---

### Task 13: Shared wwwroot Setup (Vulnerable + Secure)

**Files:**
- Create: `MysteryBoxStore/Shared/wwwroot/` (directory structure)
- Modify: Both `.csproj` files to link shared wwwroot

**Interfaces:**
- Consumes: All CSS, JS, images, libs
- Produces: Single source of truth for frontend assets

- [ ] **Step 1: Create Shared/wwwroot with css/, js/, images/, lib/ structure**
- [ ] **Step 2: Move all CSS/JS from Vulnerable/wwwroot to Shared/wwwroot (keep lib/ in each or share)**
- [ ] **Step 3: Update both .csproj with <Content> linking to Shared/wwwroot**
- [ ] **Step 4: Verify both projects build and serve identical frontend**

---

### Task 14: Database Migration, Seed Data, and Verification

**Files:**
- Migration files (auto-generated)
- Seed data in DbContext.OnModelCreating

**Interfaces:**
- Consumes: All models, DbContext
- Produces: Populated database with test data

- [ ] **Step 1: Create and run InitialCreate migration**
- [ ] **Step 2: Seed 4 Categories (Gaming, Technology, Stationery, Collectibles) with icons/colors**
- [ ] **Step 3: Seed 6 Products (1-2 per category) with names, descriptions, prices, placeholder images**
- [ ] **Step 4: Seed 1 Admin user (admin@admin.local, password: admin123 - PLAINTEXT)**
- [ ] **Step 5: Seed 1 Test user (user@test.local, password: user123 - PLAINTEXT)**
- [ ] **Step 6: Verify database schema and data with SQL queries**

---

### Task 15: Build, Test, and Verify All Requirements

**Files:**
- All project files

**Interfaces:**
- Consumes: Complete implementation
- Produces: Working application meeting all 13 verification criteria

- [ ] **Step 1: Build solution - `dotnet build MysteryBoxStore.slnx` - verify no errors**
- [ ] **Step 2: Run Vulnerable project - `dotnet run --project MysteryBoxStore.Vulnerable`**
- [ ] **Step 3: Test Home page loads with hero, categories, products**
- [ ] **Step 4: Test Products page - listing, filter, detail**
- [ ] **Step 5: Test Register - creates user, plaintext password in DB**
- [ ] **Step 6: Test Login - works, SQLi vulnerable (test with `' OR '1'='1`), logs to LoginLogs**
- [ ] **Step 7: Test Brute-force - 10+ failed logins, no lockout**
- [ ] **Step 8: Test Cart - add, update quantity, remove, persists in DB**
- [ ] **Step 9: Test BuyNow - redirect to login if not authenticated, then to checkout**
- [ ] **Step 10: Test Login redirect - after login, executes pending cart/buynow action**
- [ ] **Step 11: Test Checkout - creates order with code, saves to DB, clears cart**
- [ ] **Step 12: Test Success page - shows order code, items, total**
- [ ] **Step 13: Test Profile - shows info, XSS vulnerable (test `<script>alert(1)</script>` in name)**
- [ ] **Step 14: Test Profile Update - CSRF vulnerable (no antiforgery token)**
- [ ] **Step 15: Test Order History - only shows own orders, persists after logout/login**
- [ ] **Step 16: Test Admin - shows users table, login logs table**
- [ ] **Step 17: Verify HTTP only (no HTTPS redirect)**
- [ ] **Step 18: Verify cookie attributes (HttpOnly=false, Secure=false, SameSite=Lax)**
- [ ] **Step 19: Verify plaintext passwords in Users table**
- [ ] **Step 20: Create README.md with setup instructions, test accounts, security warnings**

---

### Task 16: README Documentation

**Files:**
- Create: `MysteryBoxStore.Vulnerable/README.md`

**Interfaces:**
- Consumes: Project knowledge
- Produces: Complete setup and usage documentation

- [ ] **Step 1: Document prerequisites (.NET 10 SDK, SQL Server LocalDB)**
- [ ] **Step 2: Document database setup (connection string, migrations)**
- [ ] **Step 3: Document running the application (HTTP only, port)**
- [ ] **Step 4: Document test accounts (admin@admin.local/admin123, user@test.local/user123)**
- [ ] **Step 5: Document all 7 vulnerabilities with test instructions**
- [ ] **Step 6: Add security warning - LOCAL ONLY, NEVER DEPLOY**