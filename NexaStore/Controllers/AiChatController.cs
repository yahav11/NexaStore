
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexaStore.Data;
using NexaStore.Services;
using NexaStore.ViewModels;
using System.Text.Json;

namespace NexaStore.Controllers
{
    [AllowAnonymous]
    public class AiChatController : Controller
    {
        private readonly GroqService _groqService;
        private readonly ILogger<AiChatController> _logger;

        private readonly AiCatalogService _catalogService;
        private readonly AiProductValidationService _validationService;
        private readonly AiResponseService _responseService;

        public AiChatController(
            ApplicationDbContext context,
            GroqService groqService,
            ILogger<AiChatController> logger)
        {
            _groqService = groqService;
            _logger = logger;

            _catalogService = new AiCatalogService(context);
            _validationService = new AiProductValidationService();
            _responseService = new AiResponseService();
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask(
            [FromBody] AiChatRequestViewModel? request,
            CancellationToken cancellationToken)
        {
            if (request == null ||
                !ModelState.IsValid ||
                string.IsNullOrWhiteSpace(request.Question))
            {
                return BadRequest(new AiChatResponseViewModel
                {
                    Success = false,
                    Message = "Please enter a valid question " +
                              "of up to 1000 characters."
                });
            }

            string question = request.Question.Trim();

            // Include zero-stock products for factual questions and comparisons.
            var availableProducts =
                await _catalogService.GetVisibleProductsAsync(
                    cancellationToken);

            if (availableProducts.Count == 0)
            {
                return Ok(new AiChatResponseViewModel
                {
                    Success = true,
                    Message = "There are currently no visible " +
                              "products in the store."
                });
            }

            // Calculate current prices using the shared service.
            DateTime utcNow = DateTime.UtcNow;

            var catalogProducts = availableProducts
                .Select(product => _catalogService.MapProduct(
                    product,
                    ProductPriceService.GetCurrentPrice(
                        product,
                        utcNow)))
                .ToList();

            // Send the question and catalog to Groq.
            var aiResponse = await GetAiResponseAsync(
                question,
                catalogProducts,
                cancellationToken);

            if (aiResponse == null)
            {
                return CreateErrorResponse(
                    StatusCodes.Status503ServiceUnavailable,
                    "The shopping assistant is currently " +
                    "unavailable. Please try again later.");
            }

            _logger.LogDebug(
                "AI selection returned {ProductIdCount} IDs; catalogAllowed={CatalogAllowedCount}; information={Information}; comparison={Comparison}.",
                aiResponse.ProductIds?.Count ?? 0,
                _validationService.GetAllowedProductIds(aiResponse, catalogProducts).Count,
                aiResponse.IsInformation,
                aiResponse.IsComparison);

            // Resolve explicit factual names from the catalog, not model-supplied IDs or filters.
            bool namedInformation = _validationService.ResolveNamedProductInformation(
                aiResponse, question, catalogProducts);

            // Accept only IDs from the original catalog.
            var allowedProductIds =
                _validationService.GetAllowedProductIds(
                    aiResponse,
                    catalogProducts);

            // Retrieve the selected products again from the database.
            var currentProducts =
                await _catalogService.GetProductsByIdsAsync(
                    allowedProductIds,
                    cancellationToken);

            // Recalculate prices using the current UTC time.
            DateTime currentUtcNow = DateTime.UtcNow;

            var currentCatalogProducts = currentProducts
                .Select(product => _catalogService.MapProduct(
                    product,
                    ProductPriceService.GetCurrentPrice(
                        product,
                        currentUtcNow)))
                .ToList();

            // Validate recommendations against current product data.
            var validatedProducts =
                _validationService.ValidateProducts(
                    aiResponse,
                    currentCatalogProducts,
                    question,
                    catalogProducts);

            _logger.LogDebug(
                "AI validation: namedInformation={NamedInformation}; allowed={AllowedCount}; current={CurrentCount}; validated={ValidatedCount}.",
                namedInformation, allowedProductIds.Count,
                currentCatalogProducts.Count, validatedProducts.Count);

            // Build the response using verified product information.
            var response = _responseService.CreateResponse(
                aiResponse,
                validatedProducts);

            return Ok(response);
        }

        private ObjectResult CreateErrorResponse(
            int statusCode,
            string message)
        {
            return StatusCode(
                statusCode,
                new AiChatResponseViewModel
                {
                    Success = false,
                    Message = message
                });
        }

        private async Task<GroqResponseViewModel?> GetAiResponseAsync(
            string question,
            List<AiProductViewModel> products,
            CancellationToken cancellationToken)
        {
            try
            {
                return await _groqService.AskAsync(
                    question,
                    products,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning(
                    "Groq API request timed out.");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(
                    "Groq API request failed. Status: {StatusCode}",
                    ex.StatusCode);
            }
            catch (JsonException)
            {
                _logger.LogWarning(
                    "Groq returned invalid JSON.");
            }
            catch (InvalidOperationException)
            {
                _logger.LogWarning(
                    "Groq configuration or response was invalid.");
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning(
                    "Groq response contained missing fields.");
            }
            catch (IndexOutOfRangeException)
            {
                _logger.LogWarning(
                    "Groq response did not contain a valid choice.");
            }

            return null;
        }
    }
}
