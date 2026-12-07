namespace MysteryBoxStore.Vulnerable.Models;

public class HomeIndexViewModel
{
    public List<Product> FeaturedProducts { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
}