using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;

namespace NexaStore.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
          string? search,
          int? categoryId,
          decimal? minPrice,
          decimal? maxPrice,
          bool inStockOnly = false,
          string? sortBy = null)
        {
            if (minPrice.HasValue && maxPrice.HasValue &&
             minPrice.Value > maxPrice.Value)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Minimum price cannot exceed maximum price.");
            }
            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => !p.IsHidden && !p.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    EF.Functions.ILike(p.Name, $"%{search.Trim()}%"));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            if (inStockOnly)
            {
                query = query.Where(p => p.StockQuantity > 0);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p =>
                    p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            var products = sortBy switch
            {
                "price_asc" => await query
                    .OrderBy(p => p.Price)
                    .ToListAsync(),

                "price_desc" => await query
                    .OrderByDescending(p => p.Price)
                    .ToListAsync(),

                _ => await query
                    .OrderBy(p => p.Name)
                    .ToListAsync()
            };

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.InStockOnly = inStockOnly;
            ViewBag.SortBy = sortBy;

            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(products);
        }
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    !p.IsHidden &&
                    !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
    }

}