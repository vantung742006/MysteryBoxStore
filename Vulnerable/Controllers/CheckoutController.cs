using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models;
using MysteryBoxStore.Vulnerable.Models.ViewModels;
using MysteryBoxStore.Vulnerable.Services;

namespace MysteryBoxStore.Vulnerable.Controllers;

[Authorize]
public class CheckoutController : BaseController
{
    private readonly ICartService _cartService;

    public CheckoutController(MysteryBoxDbContext context, ICartService cartService) : base(context)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? productId,
        int? quantity,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        var model = new CheckoutViewModel();
        if (productId.HasValue || quantity.HasValue)
        {
            if (!productId.HasValue || !quantity.HasValue ||
                productId.Value <= 0 || quantity.Value is < 1 or > 99)
            {
                return BadRequest();
            }

            var item = await GetProductItemAsync(productId.Value, quantity.Value, cancellationToken);
            if (item is null)
            {
                return NotFound();
            }

            model.ProductId = productId;
            model.Quantity = quantity;
            model.Items = new[] { item };
        }
        else
        {
            var cart = await _cartService.GetAsync(userId, cancellationToken);
            if (cart.Items.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index", "Cart");
            }

            model.Items = cart.Items;
        }

        var user = await _context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        model.RecipientName = user.FullName;
        model.RecipientPhone = user.Phone;
        model.RecipientAddress = user.Address;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> BuyNow(
        AddCartItemViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Chọn sản phẩm và số lượng từ 1 đến 99.";
            return RedirectToAction("Details", "Product", new { id = model.ProductId });
        }

        var productExists = await _context.Products
            .AnyAsync(product => product.Id == model.ProductId, cancellationToken);
        if (!productExists)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index), new
        {
            productId = model.ProductId,
            quantity = model.Quantity
        });
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(
        CheckoutViewModel model,
        CancellationToken cancellationToken)
    {
        if (model.ProductId.HasValue != model.Quantity.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Thông tin sản phẩm mua ngay không hợp lệ.");
        }

        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.Items = await GetCheckoutItemsAsync(model.ProductId, model.Quantity, userId, cancellationToken);
            return View("Index", model);
        }

        var order = new Order
        {
            OrderCode = $"MB-{Guid.NewGuid():N}",
            UserId = userId,
            RecipientName = model.RecipientName.Trim(),
            RecipientPhone = model.RecipientPhone.Trim(),
            RecipientAddress = model.RecipientAddress.Trim(),
            Notes = model.Notes?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        if (model.ProductId is int productId && model.Quantity is int buyNowQuantity)
        {
            var product = await _context.Products
                .SingleOrDefaultAsync(candidate => candidate.Id == productId, cancellationToken);
            if (product is null)
            {
                return NotFound();
            }

            order.OrderDetails.Add(new OrderDetail
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = buyNowQuantity
            });
        }
        else
        {
            var cartItems = await _context.CartItems
                .Include(item => item.Product)
                .Where(item => item.UserId == userId)
                .ToListAsync(cancellationToken);

            if (cartItems.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index", "Cart");
            }

            foreach (var item in cartItems)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    UnitPrice = item.Product.Price,
                    Quantity = item.Quantity
                });
            }

            _context.CartItems.RemoveRange(cartItems);
        }

        order.TotalAmount = order.OrderDetails.Sum(item => item.UnitPrice * item.Quantity);
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Confirmation), new { id = order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        var savedOrder = await _context.Orders
            .AsNoTracking()
            .Include(candidate => candidate.OrderDetails)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == id && candidate.UserId == userId,
                cancellationToken);

        if (savedOrder is null)
        {
            return NotFound();
        }

        return View(new OrderConfirmationViewModel
        {
            OrderCode = savedOrder.OrderCode,
            RecipientName = savedOrder.RecipientName,
            RecipientPhone = savedOrder.RecipientPhone,
            RecipientAddress = savedOrder.RecipientAddress,
            Notes = savedOrder.Notes,
            TotalAmount = savedOrder.TotalAmount,
            CreatedAt = savedOrder.CreatedAt,
            Items = savedOrder.OrderDetails.ToList()
        });
    }

    private async Task<CartItemViewModel?> GetProductItemAsync(
        int productId,
        int quantity,
        CancellationToken cancellationToken)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(product => product.Id == productId)
            .Select(product => new CartItemViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                CategoryName = product.Category.Name,
                UnitPrice = product.Price,
                Quantity = quantity
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<CartItemViewModel>> GetCheckoutItemsAsync(
        int? productId,
        int? quantity,
        int userId,
        CancellationToken cancellationToken)
    {
        if (productId.HasValue || quantity.HasValue)
        {
            if (productId is not > 0 || quantity is not (>= 1 and <= 99))
            {
                return Array.Empty<CartItemViewModel>();
            }

            var productItem = await GetProductItemAsync(productId.Value, quantity.Value, cancellationToken);
            return productItem is null ? Array.Empty<CartItemViewModel>() : new[] { productItem };
        }

        var cart = await _cartService.GetAsync(userId, cancellationToken);
        return cart.Items;
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
    }
}
