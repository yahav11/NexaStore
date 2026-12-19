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
    }
}