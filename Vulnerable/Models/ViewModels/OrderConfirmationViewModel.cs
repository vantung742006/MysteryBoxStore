using MysteryBoxStore.Vulnerable.Models;

namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class OrderConfirmationViewModel
{
    public string OrderCode { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string RecipientPhone { get; init; } = string.Empty;
    public string RecipientAddress { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public DateTime CreatedAt { get; init; }
    public IReadOnlyList<OrderDetail> Items { get; init; } = Array.Empty<OrderDetail>();
}
