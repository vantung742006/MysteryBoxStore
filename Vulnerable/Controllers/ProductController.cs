using Microsoft.AspNetCore.Mvc;
using MysteryBoxStore.Vulnerable.Data;
using MysteryBoxStore.Vulnerable.Models;
using Microsoft.EntityFrameworkCore;

namespace MysteryBoxStore.Vulnerable.Controllers;

public class ProductController : BaseController
{
    public ProductController(MysteryBoxDbContext context) : base(context)
    {
    }

    public IActionResult Index(int? category, string? search, string? sort, int page = 1)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (category.HasValue)
        {
            query = query.Where(p => p.CategoryId == category.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));
        }

        var totalProducts = query.Count();
        var sortOrder = sort switch
        {
            "newest" => "newest",
            "price-low-high" => "price-low-high",
            "price-high-low" => "price-high-low",
            _ => "name"
        };
        query = sortOrder switch
        {
            "newest" => query.OrderByDescending(p => p.Id),
            "price-low-high" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price-high-low" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var pageSize = ProductIndexViewModel.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalProducts / (double)pageSize);
        var pageNumber = Math.Max(page, 1);
        if (totalPages > 0)
        {
            pageNumber = Math.Min(pageNumber, totalPages);
        }

        var products = query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var viewModel = new ProductIndexViewModel
        {
            Products = products,
            Categories = _context.Categories.OrderBy(c => c.Name).ToList(),
            SelectedCategoryId = category,
            SearchTerm = search,
            SortOrder = sortOrder,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalProducts = totalProducts
        };

        return View(viewModel);
    }

    public IActionResult Details(int id)
    {
        var product = _context.Products
            .Include(p => p.Category)
            .FirstOrDefault(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        // Get other products from same category
        var relatedProducts = _context.Products
            .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id)
            .Take(3)
            .ToList();

        var viewModel = new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = relatedProducts
        };

        return View(viewModel);
    }
}