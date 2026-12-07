namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminOrderSummaryViewModel
{
    public int Id { get; init; }
    public string OrderCode { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public DateTime CreatedAt { get; init; }
}
