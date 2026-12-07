namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminOrderLineViewModel
{
    public string ProductName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}
