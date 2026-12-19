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

            if (validatedProducts.Count == 0)
            {
                message = "No matching available products were found. " +
                          "Try changing your requirements.";
            }
            else if (isComparison)
            {
                message = "Here is a comparison of two matching products.";
            }
            else
            {
                message = "Here are the products matching your request.";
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