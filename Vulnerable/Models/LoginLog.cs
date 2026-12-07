namespace MysteryBoxStore.Vulnerable.Models;

public class LoginLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string EmailAttempted { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}