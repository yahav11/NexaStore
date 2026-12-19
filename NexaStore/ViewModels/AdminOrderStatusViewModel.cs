using System.ComponentModel.DataAnnotations;
using NexaStore.Models;

namespace NexaStore.ViewModels
{
    public class AdminOrderStatusViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select an order status.")]
        [EnumDataType(typeof(OrderStatus))]
        [Display(Name = "New Status")]
        public OrderStatus? NewStatus { get; set; }
    }
}