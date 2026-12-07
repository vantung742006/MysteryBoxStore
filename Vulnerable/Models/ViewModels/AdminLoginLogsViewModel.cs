namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminLoginLogsViewModel
{
    public IReadOnlyList<AdminLoginLogViewModel> Logs { get; init; } =
        Array.Empty<AdminLoginLogViewModel>();
}
