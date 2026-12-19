using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiProductValidationService
    {
        public List<AiProductViewModel> ValidateProducts(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> availableProducts)
        {
            int maxProducts = aiResponse.IsComparison ? 2 : 3;

            var validatedProducts = new List<AiProductViewModel>();

            foreach (int productId in aiResponse.ProductIds.Distinct())
            {
                var product = availableProducts.FirstOrDefault(
                    p => p.Id == productId &&
                         p.StockQuantity > 0);

                if (product != null)
                {
                    validatedProducts.Add(product);
                }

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