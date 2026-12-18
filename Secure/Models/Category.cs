using System.ComponentModel.DataAnnotations.Schema;

namespace MysteryBoxStore.Secure.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    [NotMapped]
    public string SafeColor =>
        Color.Length == 7 && Color[0] == '#' && Color.AsSpan(1).ToString().All(Uri.IsHexDigit)
            ? Color
            : "#059669";
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
