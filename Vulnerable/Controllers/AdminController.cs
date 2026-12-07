using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : BaseController
{
    public AdminController(MysteryBoxDbContext context) : base(context)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new AdminDashboardViewModel
        {
            ActiveUsers = await _context.Users.CountAsync(
                user => user.IsActive && !user.IsDeleted,
                cancellationToken),
            InactiveUsers = await _context.Users.CountAsync(
                user => !user.IsActive && !user.IsDeleted,
                cancellationToken),
            DeletedUsers = await _context.Users.CountAsync(user => user.IsDeleted, cancellationToken),
            ProductCount = await _context.Products.CountAsync(cancellationToken),
            OrderCount = await _context.Orders.CountAsync(cancellationToken),
            RecentOrders = await _context.Orders
                .AsNoTracking()
                .OrderByDescending(order => order.CreatedAt)
                .Take(8)
                .Select(order => new AdminOrderSummaryViewModel
                {
                    Id = order.Id,
                    OrderCode = order.OrderCode,
                    UserName = order.User.FullName,
                    TotalAmount = order.TotalAmount,
                    CreatedAt = order.CreatedAt
                })
                .ToListAsync(cancellationToken)
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(user => user.FullName)
            .Select(user => new AdminUserSummaryViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                IsAdmin = user.IsAdmin,
                IsActive = user.IsActive,
                IsDeleted = user.IsDeleted,
                CreatedAt = user.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return View(new AdminUserListViewModel { Users = users });
    }

    [HttpGet]
    public async Task<IActionResult> UserDetails(int id, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == id)
            .Select(candidate => new AdminUserSummaryViewModel
            {
                Id = candidate.Id,
                FullName = candidate.FullName,
                Email = candidate.Email,
                Phone = candidate.Phone,
                IsAdmin = candidate.IsAdmin,
                IsActive = candidate.IsActive,
                IsDeleted = candidate.IsDeleted,
                CreatedAt = candidate.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        var orders = await _context.Orders
            .AsNoTracking()
            .Where(order => order.UserId == id)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new AdminOrderSummaryViewModel
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                UserName = order.User.FullName,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt
            })
            .ToListAsync(cancellationToken);
        var logs = await _context.LoginLogs
            .AsNoTracking()
            .Where(log => log.UserId == id)
            .OrderByDescending(log => log.AttemptedAt)
            .Take(50)
            .Select(log => new AdminLoginLogViewModel
            {
                Id = log.Id,
                EmailAttempted = log.EmailAttempted,
                UserName = log.User == null ? null : log.User.FullName,
                IpAddress = log.IpAddress,
                UserAgent = log.UserAgent,
                IsSuccess = log.IsSuccess,
                AttemptedAt = log.AttemptedAt
            })
            .ToListAsync(cancellationToken);

        return View(new AdminUserDetailsViewModel
        {
            User = user,
            Orders = orders,
            LoginLogs = logs
        });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var user = await _context.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Id == GetCurrentUserId() || user.IsDeleted)
        {
            return BadRequest();
        }

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = user.IsActive
            ? "Tài khoản đã được kích hoạt."
            : "Tài khoản đã được tạm khóa.";

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var user = await _context.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Id == GetCurrentUserId() || user.IsDeleted)
        {
            return BadRequest();
        }

        user.IsDeleted = true;
        user.IsActive = false;
        await _context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Tài khoản đã được chuyển sang trạng thái đã xóa.";

        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> LoginLogs(CancellationToken cancellationToken)
    {
        var logs = await _context.LoginLogs
            .AsNoTracking()
            .OrderByDescending(log => log.AttemptedAt)
            .Take(250)
            .Select(log => new AdminLoginLogViewModel
            {
                Id = log.Id,
                EmailAttempted = log.EmailAttempted,
                UserName = log.User == null ? null : log.User.FullName,
                IpAddress = log.IpAddress,
                UserAgent = log.UserAgent,
                IsSuccess = log.IsSuccess,
                AttemptedAt = log.AttemptedAt
            })
            .ToListAsync(cancellationToken);

        return View(new AdminLoginLogsViewModel { Logs = logs });
    }

    [HttpGet]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new AdminOrderSummaryViewModel
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                UserName = order.User.FullName,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(int id, CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(candidate => candidate.OrderDetails)
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        return View(new AdminOrderDetailsViewModel
        {
            Order = new AdminOrderSummaryViewModel
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                UserName = await _context.Users
                    .Where(user => user.Id == order.UserId)
                    .Select(user => user.FullName)
                    .SingleOrDefaultAsync(cancellationToken) ?? string.Empty,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt
            },
            RecipientName = order.RecipientName,
            RecipientPhone = order.RecipientPhone,
            RecipientAddress = order.RecipientAddress,
            Notes = order.Notes,
            Items = order.OrderDetails.Select(item => new AdminOrderLineViewModel
            {
                ProductName = item.ProductName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity
            }).ToList()
        });
    }

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : 0;
    }
}
