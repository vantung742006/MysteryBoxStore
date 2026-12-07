using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models.ViewModels;
using MysteryBoxStore.Vulnerable.Services;

namespace MysteryBoxStore.Vulnerable.Controllers;

public class CartController : BaseController
{
    private readonly ICartService _cartService;

    public CartController(MysteryBoxDbContext context, ICartService cartService) : base(context)
    {
        _cartService = cartService;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        return View(await _cartService.GetAsync(userId, cancellationToken));
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Add(AddCartItemViewModel model, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction(
                "Login",
                "Account",
                new { pendingProductId = model.ProductId, pendingQuantity = model.Quantity });
        }

        if (!ModelState.IsValid || !TryGetUserId(out var userId))
        {
            TempData["ErrorMessage"] = "Chọn sản phẩm và số lượng từ 1 đến 99.";
            return RedirectToAction("Details", "Product", new { id = model.ProductId });
        }

        var result = await _cartService.AddAsync(userId, model.ProductId, model.Quantity, cancellationToken);
        if (result.Status == CartOperationStatus.NotFound)
        {
            return NotFound();
        }

        TempData[result.Status == CartOperationStatus.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Status == CartOperationStatus.Success
                ? "Đã cập nhật giỏ hàng."
                : "Tổng số lượng của một sản phẩm không được vượt quá 99.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Update(UpdateCartItemViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Số lượng phải từ 1 đến 99.";
            return RedirectToAction(nameof(Index));
        }

        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        var result = await _cartService.UpdateAsync(userId, model.Id, model.Quantity, cancellationToken);
        if (result.Status == CartOperationStatus.NotFound)
        {
            return NotFound();
        }

        TempData[result.Status == CartOperationStatus.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Status == CartOperationStatus.Success
                ? "Đã cập nhật số lượng."
                : "Số lượng phải từ 1 đến 99.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Remove(int id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        var result = await _cartService.RemoveAsync(userId, id, cancellationToken);
        if (result.Status == CartOperationStatus.NotFound)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        await _cartService.ClearAsync(userId, cancellationToken);
        TempData["SuccessMessage"] = "Đã xóa toàn bộ giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
    }
}
