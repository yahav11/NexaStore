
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
                          "available in our catalog. " +
                          "Please review the available product details.";

                isComparison = false;
            }
            else if (aiResponse.IsComparison && !isComparison)
            {
                message = "No matching pair of available products " +
                          "was found for comparison. " +
                          "Try changing your requirements.";
            }
            else if (validatedProducts.Count == 0)
            {
                message = "No matching available products were found. " +
                          "Try changing your requirements.";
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
