namespace MysteryBoxStore.Secure.Models.ViewModels;

public enum CartOperationStatus
{
    Success,
    NotFound,
    InvalidQuantity
}

public sealed record CartOperationResult(CartOperationStatus Status, int ItemCount);
