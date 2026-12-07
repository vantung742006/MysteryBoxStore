namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminOrderDetailsViewModel
{
    public AdminOrderSummaryViewModel Order { get; init; } = new();
    public string RecipientName { get; init; } = string.Empty;
    public string RecipientPhone { get; init; } = string.Empty;
    public string RecipientAddress { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public IReadOnlyList<AdminOrderLineViewModel> Items { get; init; } =
        Array.Empty<AdminOrderLineViewModel>();
}
