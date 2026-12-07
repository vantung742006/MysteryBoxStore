using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models;
using Microsoft.EntityFrameworkCore;

namespace MysteryBoxStore.Vulnerable.Controllers;

public class BaseController : Controller
{
    protected readonly MysteryBoxDbContext _context;

    public BaseController(MysteryBoxDbContext context)
    {
        _context = context;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);

        // Pass categories to all views for navbar category bar
        ViewBag.Categories = _context.Categories
            .OrderBy(c => c.Name)
            .ToList();

        // Pass cart count if user is authenticated
        if (User.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                var cartCount = _context.CartItems
                    .Where(c => c.UserId == userId)
                    .Sum(c => c.Quantity);
                ViewBag.CartCount = cartCount;
            }
        }
    }
}