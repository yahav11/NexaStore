using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiProductValidationService
    {
        public List<int> GetAllowedProductIds(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> originalCatalog)
        {
            if (aiResponse.ProductIds == null)
            {
                return new List<int>();
            }

            var allowedIds = originalCatalog
                .Select(p => p.Id)
                .ToHashSet();

            return aiResponse.ProductIds
                .Where(id => allowedIds.Contains(id))
                .Distinct()
                .ToList();
        }

        public List<AiProductViewModel> ValidateProducts(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> availableProducts)
        {
            var validatedProducts = new List<AiProductViewModel>();

            int maxProducts = aiResponse.IsComparison ? 2 : 3;

            if (aiResponse.MinBudget.HasValue &&
                aiResponse.MinBudget.Value < 0)
            {
                return validatedProducts;
            }

            if (aiResponse.MaxBudget.HasValue &&
                aiResponse.MaxBudget.Value < 0)
            {
                return validatedProducts;
            }

            if (aiResponse.MinBudget.HasValue &&
                aiResponse.MaxBudget.HasValue &&
                aiResponse.MinBudget.Value >
                aiResponse.MaxBudget.Value)
            {
                return validatedProducts;
            }

            if (aiResponse.ProductIds == null)
            {
                return validatedProducts;
            }

            foreach (int productId in aiResponse.ProductIds.Distinct())
            {
                var product = availableProducts.FirstOrDefault(
                    p => p.Id == productId &&
                         p.StockQuantity > 0);

                if (product == null)
                {
                    continue;
                }

                if (aiResponse.MaxBudget.HasValue &&
                    product.CurrentPrice > aiResponse.MaxBudget.Value)
                {
                    continue;
                }

                if (aiResponse.MinBudget.HasValue &&
                    product.CurrentPrice < aiResponse.MinBudget.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(
                    aiResponse.RequestedCategory) &&
                    !string.Equals(
                        product.CategoryName,
                        aiResponse.RequestedCategory.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                validatedProducts.Add(product);

                if (validatedProducts.Count == maxProducts)
                {
                    break;
                }
            }

            if (aiResponse.IsComparison &&
                validatedProducts.Count != 2)
            {
                validatedProducts.Clear();
            }

            return validatedProducts;
        }
    }
}