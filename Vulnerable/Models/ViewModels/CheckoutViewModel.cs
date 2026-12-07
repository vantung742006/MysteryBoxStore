using System.ComponentModel.DataAnnotations;

namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class CheckoutViewModel
{
    [Required]
    [StringLength(100)]
    public string RecipientName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20)]
    public string RecipientPhone { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string RecipientAddress { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? ProductId { get; set; }

    [Range(1, 99)]
    public int? Quantity { get; set; }

    public IReadOnlyList<CartItemViewModel> Items { get; set; } = Array.Empty<CartItemViewModel>();
    public int ItemCount => Items.Sum(item => item.Quantity);
    public decimal TotalAmount => Items.Sum(item => item.LineTotal);
}
