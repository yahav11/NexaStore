
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NexaStore.ViewModels
{
    public class AdminDiscountViewModel
    {
        public int Id { get; set; }

        [ValidateNever]
        public string ProductName { get; set; } = string.Empty;

        public decimal CurrentPrice { get; set; }

        public bool HasSavedDiscount { get; set; }

        [Required(ErrorMessage = "Please enter a discount price.")]
        [Range(typeof(decimal), "0.01", "999999.99")]
        [Display(Name = "Discount Price")]
        public decimal? DiscountPrice { get; set; }

        [Required(ErrorMessage = "Please select a start date.")]
        [Display(Name = "Discount Start Date (UTC)")]
        public DateTime? DiscountStartDate { get; set; }

        [Required(ErrorMessage = "Please select an end date.")]
        [Display(Name = "Discount End Date (UTC)")]
        public DateTime? DiscountEndDate { get; set; }
    }
}
