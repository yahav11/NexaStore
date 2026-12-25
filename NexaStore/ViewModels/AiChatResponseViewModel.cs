namespace NexaStore.ViewModels
{
    public class AiChatResponseViewModel
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public bool IsComparison { get; set; }

        public List<AiProductViewModel> Products { get; set; } = new();
    }
}