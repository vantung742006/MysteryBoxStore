using System.ComponentModel.DataAnnotations;

namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class AddCartItemViewModel
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; } = 1;
}
