namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class CartViewModel
{
    public IReadOnlyList<CartItemViewModel> Items { get; init; } = Array.Empty<CartItemViewModel>();
    public int ItemCount => Items.Sum(item => item.Quantity);
    public decimal Subtotal => Items.Sum(item => item.LineTotal);
}
