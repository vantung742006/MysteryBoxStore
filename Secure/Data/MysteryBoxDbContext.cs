using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Secure.Models;

namespace MysteryBoxStore.Secure.Data;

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
            // Existing products (Ids 1-6)
            new Product { Id = 1, Name = "Mystery Gaming Box", Description = "Chứa các phụ kiện gaming ngẫu nhiên: chuột, bàn phím, tai nghe, mousepad...", Price = 299000, ImageUrl = "/images/products/gaming-box.svg", CategoryId = 1 },
            new Product { Id = 2, Name = "Pro Gaming Mystery Box", Description = "Hộp mystery cao cấp với cơ hội nhận gear gaming hạng nặng", Price = 799000, ImageUrl = "/images/products/pro-gaming-box.svg", CategoryId = 1 },
            new Product { Id = 3, Name = "Tech Mystery Box", Description = "Thiết bị công nghệ ngẫu nhiên: USB, power bank, cáp sạc, dongle...", Price = 199000, ImageUrl = "/images/products/tech-box.svg", CategoryId = 2 },
            new Product { Id = 4, Name = "Smart Home Mystery Box", Description = "Thiết bị nhà thông minh: bóng đèn, cảm biến, smart plug...", Price = 499000, ImageUrl = "/images/products/smart-home-box.svg", CategoryId = 2 },
            new Product { Id = 5, Name = "Stationery Mystery Box", Description = "Bộ văn phòng phẩm đẹp: bút, sổ, sticker, washi tape...", Price = 99000, ImageUrl = "/images/products/stationery-box.svg", CategoryId = 3 },
            new Product { Id = 6, Name = "Collectible Mystery Box", Description = "Đồ sưu tầm hiếm: figurine, card, pin, keycap artisan...", Price = 399000, ImageUrl = "/images/products/collectible-box.svg", CategoryId = 4 },

            // New products (Ids 7-20)
            new Product { Id = 7, Name = "Hộp Mystery Gaming Đỉnh Cao", Description = "Hộp surprise chứa đồng hồ gaming mechanical, chuột có ánh nền RGB, và tai nghe gaming chất lượng cao", Price = 599000, ImageUrl = "/images/products/product-7.svg", CategoryId = 1 },
            new Product { Id = 8, Name = "Bộ Phụ Kiện Gaming Combo", Description = "Bộ gồm chuột gaming có senssor cao độ, bàn phím cơ 60%, và chuột chu cơ gaming", Price = 349000, ImageUrl = "/images/products/product-8.svg", CategoryId = 1 },
            new Product { Id = 9, Name = "Thiết Bị Công nghệ Đông Mới", Description = "Đồng hồ thông minh, power bank dự phòng 20000mAh, và dongle chuyển đổi đa chức năng", Price = 279000, ImageUrl = "/images/products/product-9.svg", CategoryId = 2 },
            new Product { Id = 10, Name = "Bộ Sử Dụng Giấy Nghệ", Description = "Bộ bao bì gift cao cấp, bút gel màu đa sắc, và clipboard 목재 tự làm", Price = 129000, ImageUrl = "/images/products/product-10.svg", CategoryId = 3 },
            new Product { Id = 11, Name = "Kệ Hiển Thị Collection Gaming", Description = "Khe treo tường để展示 figure gaming, card collection, và accessories với thiết kế chuyên nghiệp", Price = 899000, ImageUrl = "/images/products/product-11.svg", CategoryId = 1 },
            new Product { Id = 12, Name = "Bộ Cắm Xe Điện Thông Minh", Description = "Cắm vào socket, đèn điều khiển thông qua ứng dụng, và cảm biến ánh sáng tự động", Price = 699000, ImageUrl = "/images/products/product-12.svg", CategoryId = 2 },
            new Product { Id = 13, Name = "Bộ Sách Assortment Tân Tạo", Description = "Bộ 3 cuốn sách khác nhau: nấu ăn, du lịch, và phát triển bản thân với bìa tập màu", Price = 189000, ImageUrl = "/images/products/product-13.svg", CategoryId = 3 },
            new Product { Id = 14, Name = "Figurine Limited Edition", Description = "Figurinite.character nổi tiếng bản giới hạn, số tổng xuất 500 chiếc chỉ", Price = 1290000, ImageUrl = "/images/products/product-14.svg", CategoryId = 4 },
            new Product { Id = 15, Name = "Set Tai Nghe Gaming Wireless", Description = "Tai nghe gaming không dây 7.1 surround, mic bo mũi, và thùng bass verstärkt", Price = 2490000, ImageUrl = "/images/products/product-15.svg", CategoryId = 1 },
            new Product { Id = 16, Name = "Keo Két Phong Cách Thời Trang", Description = "Keo két đồ bơi, keo sải giày, và bộ keo đa dụng cao độ cho đồ gia dụng", Price = 399000, ImageUrl = "/images/products/product-16.svg", CategoryId = 2 },
            new Product { Id = 17, Name = "Bộ Sách Assortment Tân Tạo", Description = "Bộ 3 cuốn sách khác nhau: nấu ăn, du lịch, và phát triển bản thân với bìa tập màu", Price = 299000, ImageUrl = "/images/products/product-17.svg", CategoryId = 3 },
            new Product { Id = 18, Name = "Pin Keycap artisan Thuật Thuật", Description = "Set 4 pin keycap thủ công làm từ thanh thoát, khe cuốn, và hoàn mỹ tinh bối", Price = 450000, ImageUrl = "/images/products/product-18.svg", CategoryId = 4 },
            new Product { Id = 19, Name = "Chiếc Túi Vầm Gaming Độc Bản", Description = "Túi vầm lớn với thiết kế gaming, chống nước, và nhiều ngăn chứa accessories", Price = 750000, ImageUrl = "/images/products/product-19.svg", CategoryId = 1 },
            new Product { Id = 20, Name = "Bộ Đèn Phong Cách Thông Minh", Description = "Bộ 3 đèn led dimmer, đèn table thiết kế hiện đại, và đèn sàng không dây", Price = 599000, ImageUrl = "/images/products/product-20.svg", CategoryId = 2 }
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