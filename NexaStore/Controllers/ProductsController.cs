
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;
using NexaStore.Services;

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
            bool onSaleOnly = false,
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
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => !p.IsHidden && !p.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = $"%{search.Trim()}%";

                query = query.Where(p =>
                    EF.Functions.ILike(p.Name, keyword) ||
                    EF.Functions.ILike(p.Description, keyword) ||
                    EF.Functions.ILike(p.Specifications, keyword) ||
                    EF.Functions.ILike(p.Category.Name, keyword));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            if (inStockOnly)
            {
                query = query.Where(p =>
                    p.StockQuantity > 0);
            }

            var products = await query.ToListAsync();

            DateTime utcNow = DateTime.UtcNow;

            var pricedProducts = products
                .Select(p => new
                {
                    Product = p,
                    CurrentPrice =
                        ProductPriceService.GetCurrentPrice(p, utcNow)
                });

            if (minPrice.HasValue)
            {
                pricedProducts = pricedProducts.Where(p =>
                    p.CurrentPrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                pricedProducts = pricedProducts.Where(p =>
                    p.CurrentPrice <= maxPrice.Value);
            }

            if (onSaleOnly)
            {
                pricedProducts = pricedProducts.Where(p =>
                    p.CurrentPrice < p.Product.Price);
            }

            var salesByProduct = await _context.OrderItems
                .AsNoTracking()
                .GroupBy(item => item.ProductId)
                .Select(group => new
                {
                    ProductId = group.Key,
                    UnitsSold = group.Sum(item => item.Quantity)
                })
                .ToDictionaryAsync(x => x.ProductId, x => x.UnitsSold);

            var sortedProducts = sortBy switch
            {
                "popularity" => pricedProducts
                    .OrderByDescending(p =>
                        salesByProduct.GetValueOrDefault(
                            p.Product.Id, 0))
                    .ThenBy(p => p.Product.Name)
                    .Select(p => p.Product)
                    .ToList(),

                "price_asc" => pricedProducts
                    .OrderBy(p => p.CurrentPrice)
                    .Select(p => p.Product)
                    .ToList(),

                "price_desc" => pricedProducts
                    .OrderByDescending(p => p.CurrentPrice)
                    .Select(p => p.Product)
                    .ToList(),

                _ => pricedProducts
                    .OrderBy(p => p.Product.Name)
                    .Select(p => p.Product)
                    .ToList()
            };

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.InStockOnly = inStockOnly;
            ViewBag.OnSaleOnly = onSaleOnly;
            ViewBag.SortBy = sortBy;

            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(sortedProducts);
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
                return NotFound("This product is not available.");
            }

            return View(product);
        }
    }
}
