namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AdminLoginLogViewModel
{
    public int Id { get; init; }
    public string EmailAttempted { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string IpAddress { get; init; } = string.Empty;
    public string UserAgent { get; init; } = string.Empty;
    public bool IsSuccess { get; init; }
    public DateTime AttemptedAt { get; init; }
}
