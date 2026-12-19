using NexaStore.Models;

namespace NexaStore.ViewModels
{
    public class AdminCustomerOrdersViewModel
    {
        public string CustomerId { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty;

        public string CustomerEmail { get; set; } = string.Empty;

        public List<Order> Orders { get; set; } = new();
    }
}