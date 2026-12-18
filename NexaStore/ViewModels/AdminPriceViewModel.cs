using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NexaStore.ViewModels
{
    public class AdminPriceViewModel
    {
        public int Id { get; set; }

        [ValidateNever]
        public string ProductName { get; set; } = string.Empty;

        public decimal CurrentPrice { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "999999.99",
            ErrorMessage = "Please enter a valid price.")]
        [Display(Name = "New Price")]
        public decimal NewPrice { get; set; }
    }
}