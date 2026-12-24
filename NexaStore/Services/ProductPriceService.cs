using NexaStore.Models;

namespace NexaStore.Services
{
    public static class ProductPriceService
    {
        public static decimal GetCurrentPrice(Product product, DateTime utcNow)
        {
            if (product.DiscountPrice.HasValue &&
                product.DiscountStartDate.HasValue &&
                product.DiscountEndDate.HasValue &&
                utcNow >= product.DiscountStartDate.Value &&
                utcNow < product.DiscountEndDate.Value)
            {
                return product.DiscountPrice.Value;
            }

            return product.Price;
        }
    }
}