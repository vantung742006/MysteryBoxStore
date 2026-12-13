namespace MysteryBoxStore.Secure.Models;

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Product> RelatedProducts { get; set; } = new();
}