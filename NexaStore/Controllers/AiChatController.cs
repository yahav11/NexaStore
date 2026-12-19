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
        public IActionResult Ask(
            [FromBody] AiChatRequestViewModel? request)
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

            // Temporary response until ProductPriceService is available.
            return CreateErrorResponse(
                StatusCodes.Status503ServiceUnavailable,
                "The shopping assistant is currently " +
                "unavailable. Please try again later.");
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
            catch (ArgumentOutOfRangeException)
            {
                _logger.LogWarning(
                    "Groq response did not contain a valid choice.");
            }

            return null;
        }
    }
}