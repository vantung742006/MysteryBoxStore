namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminUserDetailsViewModel
{
    public AdminUserSummaryViewModel User { get; init; } = new();
    public IReadOnlyList<AdminOrderSummaryViewModel> Orders { get; init; } =
        Array.Empty<AdminOrderSummaryViewModel>();
    public IReadOnlyList<AdminLoginLogViewModel> LoginLogs { get; init; } =
        Array.Empty<AdminLoginLogViewModel>();
}
