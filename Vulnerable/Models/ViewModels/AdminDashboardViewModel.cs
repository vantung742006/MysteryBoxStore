namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int ActiveUsers { get; init; }
    public int InactiveUsers { get; init; }
    public int DeletedUsers { get; init; }
    public int ProductCount { get; init; }
    public int OrderCount { get; init; }
    public IReadOnlyList<AdminOrderSummaryViewModel> RecentOrders { get; init; } =
        Array.Empty<AdminOrderSummaryViewModel>();
}
