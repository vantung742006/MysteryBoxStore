namespace MysteryBoxStore.Vulnerable.Models;

public class ProductIndexViewModel
{
    public const int DefaultPageSize = 4;

    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public int? SelectedCategoryId { get; set; }
    public string? SearchTerm { get; set; }
    public string SortOrder { get; set; } = "name";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;
    public int TotalProducts { get; set; }
    public int TotalPages => (TotalProducts + PageSize - 1) / PageSize;
    public int FirstProductNumber => TotalProducts == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
    public int LastProductNumber => Math.Min(PageNumber * PageSize, TotalProducts);
}