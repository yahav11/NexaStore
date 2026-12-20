using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;
using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiCatalogService
    {
        private readonly ApplicationDbContext _context;

        public AiCatalogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Product>> GetAvailableProductsAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p =>
                    !p.IsHidden &&
                    !p.IsDeleted &&
                    p.StockQuantity > 0)
                .OrderBy(p => p.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Product>> GetProductsByIdsAsync(
            List<int> productIds,
            CancellationToken cancellationToken = default)
        {
            if (productIds.Count == 0)
            {
                return new List<Product>();
            }

            return await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p =>
                    productIds.Contains(p.Id) &&
                    !p.IsHidden &&
                    !p.IsDeleted &&
                    p.StockQuantity > 0)
                .ToListAsync(cancellationToken);
        }

        public AiProductViewModel MapProduct(
            Product product,
            decimal currentPrice)
        {
            return new AiProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                CategoryName = product.Category.Name,
                Description = product.Description,
                Specifications = product.Specifications,
                ImageUrl = product.ImageUrl,
                OriginalPrice = product.Price,
                CurrentPrice = currentPrice,
                StockQuantity = product.StockQuantity
            };
        }
    }
}