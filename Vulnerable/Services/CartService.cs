using Microsoft.EntityFrameworkCore;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Services;

public class CartService : ICartService
{
    private readonly MysteryBoxDbContext _context;

    public CartService(MysteryBoxDbContext context)
    {
        _context = context;
    }

    public async Task<CartViewModel> GetAsync(int userId, CancellationToken cancellationToken)
    {
        ValidateUserId(userId);

        var items = await _context.CartItems
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.Id)
            .Select(item => new CartItemViewModel
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                ImageUrl = item.Product.ImageUrl,
                CategoryName = item.Product.Category.Name,
                UnitPrice = item.Product.Price,
                Quantity = item.Quantity
            })
            .ToListAsync(cancellationToken);

        return new CartViewModel { Items = items };
    }

    public async Task<CartOperationResult> AddAsync(
        int userId,
        int productId,
        int quantity,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        if (quantity is < 1 or > 99)
        {
            return await ResultAsync(CartOperationStatus.InvalidQuantity, userId, cancellationToken);
        }

        var productExists = await _context.Products
            .AnyAsync(product => product.Id == productId, cancellationToken);
        if (!productExists)
        {
            return await ResultAsync(CartOperationStatus.NotFound, userId, cancellationToken);
        }

        var item = await _context.CartItems
            .FirstOrDefaultAsync(
                cartItem => cartItem.UserId == userId && cartItem.ProductId == productId,
                cancellationToken);

        if (item is null)
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            if (item.Quantity + quantity > 99)
            {
                return await ResultAsync(CartOperationStatus.InvalidQuantity, userId, cancellationToken);
            }

            item.Quantity += quantity;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await ResultAsync(CartOperationStatus.Success, userId, cancellationToken);
    }

    public async Task<CartOperationResult> UpdateAsync(
        int userId,
        int cartItemId,
        int quantity,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        if (quantity is < 1 or > 99)
        {
            return await ResultAsync(CartOperationStatus.InvalidQuantity, userId, cancellationToken);
        }

        var item = await _context.CartItems
            .SingleOrDefaultAsync(
                cartItem => cartItem.Id == cartItemId && cartItem.UserId == userId,
                cancellationToken);
        if (item is null)
        {
            return await ResultAsync(CartOperationStatus.NotFound, userId, cancellationToken);
        }

        item.Quantity = quantity;
        await _context.SaveChangesAsync(cancellationToken);
        return await ResultAsync(CartOperationStatus.Success, userId, cancellationToken);
    }

    public async Task<CartOperationResult> RemoveAsync(
        int userId,
        int cartItemId,
        CancellationToken cancellationToken)
    {
        ValidateUserId(userId);

        var item = await _context.CartItems
            .SingleOrDefaultAsync(
                cartItem => cartItem.Id == cartItemId && cartItem.UserId == userId,
                cancellationToken);
        if (item is null)
        {
            return await ResultAsync(CartOperationStatus.NotFound, userId, cancellationToken);
        }

        _context.CartItems.Remove(item);
        await _context.SaveChangesAsync(cancellationToken);
        return await ResultAsync(CartOperationStatus.Success, userId, cancellationToken);
    }

    public async Task ClearAsync(int userId, CancellationToken cancellationToken)
    {
        ValidateUserId(userId);

        var items = await _context.CartItems
            .Where(cartItem => cartItem.UserId == userId)
            .ToListAsync(cancellationToken);
        if (items.Count == 0)
        {
            return;
        }

        _context.CartItems.RemoveRange(items);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<CartOperationResult> ResultAsync(
        CartOperationStatus status,
        int userId,
        CancellationToken cancellationToken)
    {
        var itemCount = await _context.CartItems
            .Where(item => item.UserId == userId)
            .SumAsync(item => (int?)item.Quantity, cancellationToken) ?? 0;

        return new CartOperationResult(status, itemCount);
    }

    private static void ValidateUserId(int userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(userId));
        }
    }
}
