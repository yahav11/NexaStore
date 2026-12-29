
using System.Text.Json.Serialization;

namespace NexaStore.ViewModels
{
    public class GroqResponseViewModel
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("product_ids")]
        public List<int> ProductIds { get; set; } = new();

        [JsonPropertyName("is_comparison")]
        public bool IsComparison { get; set; }

        [JsonPropertyName("is_information")]
        public bool IsInformation { get; set; }

        [JsonPropertyName("max_budget")]
        public decimal? MaxBudget { get; set; }

        [JsonPropertyName("min_budget")]
        public decimal? MinBudget { get; set; }

        [JsonPropertyName("requested_category")]
        public string? RequestedCategory { get; set; }

        [JsonPropertyName("information_missing")]
        public bool InformationMissing { get; set; }
    }
}
