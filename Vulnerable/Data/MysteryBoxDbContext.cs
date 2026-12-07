using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Vulnerable.Models;

namespace MysteryBoxStore.Vulnerable.Data;

public class MysteryBoxDbContext : DbContext
{
    public MysteryBoxDbContext(DbContextOptions<MysteryBoxDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;
    public DbSet<Category> Categories { get; set; } = null!;
    public DbSet<CartItem> CartItems { get; set; } = null!;
    public DbSet<Order> Orders { get; set; } = null!;
    public DbSet<OrderDetail> OrderDetails { get; set; } = null!;
    public DbSet<LoginLog> LoginLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.Color).HasMaxLength(20);
        });

        // Product
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.HasOne(e => e.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Password).IsRequired().HasMaxLength(200); // Plaintext - VULNERABLE
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // CartItem
        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.User)
                .WithMany(u => u.CartItems)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.CartItems)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Order
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OrderCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.OrderCode).IsUnique();
            entity.Property(e => e.RecipientName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.RecipientPhone).IsRequired().HasMaxLength(20);
            entity.Property(e => e.RecipientAddress).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.HasOne(e => e.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // OrderDetail
        modelBuilder.Entity<OrderDetail>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");
            entity.HasOne(e => e.Order)
                .WithMany(o => o.OrderDetails)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.OrderDetails)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // LoginLog
        modelBuilder.Entity<LoginLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmailAttempted).IsRequired().HasMaxLength(200);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.HasOne(e => e.User)
                .WithMany(u => u.LoginLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Seed Data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        // Categories
        var categories = new List<Category>
        {
            new Category { Id = 1, Name = "Gaming", Icon = "controller", Color = "#8B5CF6" },
            new Category { Id = 2, Name = "Technology", Icon = "cpu-chip", Color = "#06B6D4" },
            new Category { Id = 3, Name = "Stationery", Icon = "pencil", Color = "#F59E0B" },
            new Category { Id = 4, Name = "Collectibles", Icon = "sparkles", Color = "#EC4899" }
        };
        modelBuilder.Entity<Category>().HasData(categories);

        // Products
        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Mystery Gaming Box", Description = "Chứa các phụ kiện gaming ngẫu nhiên: chuột, bàn phím, tai nghe, mousepad...", Price = 299000, ImageUrl = "/images/products/gaming-box.jpg", CategoryId = 1 },
            new Product { Id = 2, Name = "Pro Gaming Mystery Box", Description = "Hộp mystery cao cấp với cơ hội nhận gear gaming hạng nặng", Price = 799000, ImageUrl = "/images/products/pro-gaming-box.jpg", CategoryId = 1 },
            new Product { Id = 3, Name = "Tech Mystery Box", Description = "Thiết bị công nghệ ngẫu nhiên: USB, power bank, cáp sạc, dongle...", Price = 199000, ImageUrl = "/images/products/tech-box.jpg", CategoryId = 2 },
            new Product { Id = 4, Name = "Smart Home Mystery Box", Description = "Thiết bị nhà thông minh: bóng đèn, cảm biến, smart plug...", Price = 499000, ImageUrl = "/images/products/smart-home-box.jpg", CategoryId = 2 },
            new Product { Id = 5, Name = "Stationery Mystery Box", Description = "Bộ văn phòng phẩm đẹp: bút, sổ, sticker, washi tape...", Price = 99000, ImageUrl = "/images/products/stationery-box.jpg", CategoryId = 3 },
            new Product { Id = 6, Name = "Collectible Mystery Box", Description = "Đồ sưu tầm hiếm: figurine, card, pin, keycap artisan...", Price = 399000, ImageUrl = "/images/products/collectible-box.jpg", CategoryId = 4 }
        };
        modelBuilder.Entity<Product>().HasData(products);

        // Users - PLAINTEXT PASSWORDS - VULNERABLE
        var adminCreatedAt = new DateTime(2026, 12, 6, 15, 22, 46, 284, DateTimeKind.Utc).AddTicks(5920);
        var testUserCreatedAt = new DateTime(2026, 12, 6, 15, 22, 46, 284, DateTimeKind.Utc).AddTicks(6779);
        var users = new List<User>
        {
            new User { Id = 1, FullName = "Admin User", Email = "admin@admin.local", Password = "admin123", Phone = "0123456789", Address = "Admin Address", CreatedAt = adminCreatedAt, IsAdmin = true },
            new User { Id = 2, FullName = "Test User", Email = "user@test.local", Password = "user123", Phone = "0987654321", Address = "User Address", CreatedAt = testUserCreatedAt, IsAdmin = false }
        };
        modelBuilder.Entity<User>().HasData(users);
    }
}