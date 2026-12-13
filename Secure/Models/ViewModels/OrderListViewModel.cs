using MysteryBoxStore.Secure.Models;

namespace MysteryBoxStore.Secure.Models.ViewModels;

public class OrderListViewModel
{
    public IReadOnlyList<Order> Orders { get; init; } = Array.Empty<Order>();
}
