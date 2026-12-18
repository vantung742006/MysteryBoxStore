using System.ComponentModel.DataAnnotations;

namespace MysteryBoxStore.Secure.Models.ViewModels;

public class LoginViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;

    [StringLength(2048)]
    public string? ReturnUrl { get; set; }

    [StringLength(32)]
    public string? PendingAction { get; set; }

    public int? PendingProductId { get; set; }

    public int? PendingQuantity { get; set; }
}
