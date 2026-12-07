namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminUserListViewModel
{
    public IReadOnlyList<AdminUserSummaryViewModel> Users { get; init; } =
        Array.Empty<AdminUserSummaryViewModel>();
}
