using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MysteryBoxStore.Secure.Data;
using MysteryBoxStore.Secure.Models;
using MysteryBoxStore.Secure.Services;
using Microsoft.EntityFrameworkCore;

namespace MysteryBoxStore.Secure.Controllers;

public class HomeController : BaseController
{
    public HomeController(MysteryBoxDbContext context) : base(context)
    {
    }

    public IActionResult Index()
    {
        var featuredProducts = _context.Products
            .Include(p => p.Category)
            .Take(6)
            .ToList();

        var viewModel = new HomeIndexViewModel
        {
            FeaturedProducts = featuredProducts,
            Categories = _context.Categories
                .Include(c => c.Products)
                .ToList()
        };

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Information(string? slug)
    {
        if (!StoreInformationPages.TryGet(slug, out var page))
        {
            return NotFound();
        }

        return View(page);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}