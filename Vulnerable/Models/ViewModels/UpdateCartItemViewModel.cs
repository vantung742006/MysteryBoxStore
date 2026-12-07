using System.ComponentModel.DataAnnotations;

namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class UpdateCartItemViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; } = 1;
}
