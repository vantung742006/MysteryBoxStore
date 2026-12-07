using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Services;

public interface ICartService
{
    Task<CartViewModel> GetAsync(int userId, CancellationToken cancellationToken);
    Task<CartOperationResult> AddAsync(int userId, int productId, int quantity, CancellationToken cancellationToken);
    Task<CartOperationResult> UpdateAsync(int userId, int cartItemId, int quantity, CancellationToken cancellationToken);
    Task<CartOperationResult> RemoveAsync(int userId, int cartItemId, CancellationToken cancellationToken);
    Task ClearAsync(int userId, CancellationToken cancellationToken);
}
