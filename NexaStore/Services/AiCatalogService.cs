using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;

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
    }
}