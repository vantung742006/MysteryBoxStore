namespace MysteryBoxStore.Vulnerable.Models;

public class OrderDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string ProductName { get; set; } = string.Empty; // Snapshot at purchase time
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}