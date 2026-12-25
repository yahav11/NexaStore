namespace NexaStore.ViewModels
{
    public class AiProductViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Specifications { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public decimal OriginalPrice { get; set; }

        public decimal CurrentPrice { get; set; }

        public int StockQuantity { get; set; }
    }
}