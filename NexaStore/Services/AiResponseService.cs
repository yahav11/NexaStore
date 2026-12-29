
using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiResponseService
    {
        public AiChatResponseViewModel CreateResponse(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> validatedProducts)
        {
            bool isComparison =
                aiResponse.IsComparison &&
                validatedProducts.Count == 2;

            string message;

            if (aiResponse.InformationMissing)
            {
                message = "The requested specification is not " +
                          "available in the selected product details. " +
                          "Please review the stored catalog information.";
            }
            else if (aiResponse.IsComparison && !isComparison)
            {
                message = "No matching pair of catalog products " +
                          "was found for comparison. " +
                          "Try changing your requirements.";
            }
            else if (validatedProducts.Count == 0)
            {
                message = "No matching available products were found. " +
                          "Try changing your requirements.";
            }
            else if (aiResponse.IsInformation)
            {
                message = "Here are the current database-backed product details.";
            }
            else if (isComparison)
            {
                message = "Here is a comparison of " +
                          $"{validatedProducts[0].Name} and " +
                          $"{validatedProducts[1].Name}, " +
                          "based on our current catalog.";
            }
            else if (validatedProducts.Count == 1)
            {
                message = $"I found {validatedProducts[0].Name} " +
                          "in the current catalog. Check the listed specifications against your requirements.";
            }
            else
            {
                message = $"I found {validatedProducts.Count} " +
                          "available products in the current catalog. Check the listed specifications against your requirements.";
            }

            if (validatedProducts.Any(product => product.StockQuantity < 1))
            {
                message += " One or more of these products are out of stock and cannot be purchased.";
            }

            return new AiChatResponseViewModel
            {
                Success = true,
                Message = message,
                IsComparison = isComparison,
                Products = validatedProducts
            };
        }
    }
}
