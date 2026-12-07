using MysteryBoxStore.Vulnerable.Models;

namespace MysteryBoxStore.Vulnerable.Models.ViewModels;

public class OrderListViewModel
{
    public IReadOnlyList<Order> Orders { get; init; } = Array.Empty<Order>();
}
