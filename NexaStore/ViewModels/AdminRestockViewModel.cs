using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NexaStore.ViewModels
{
    public class AdminRestockViewModel
    {
        public int Id { get; set; }

        [ValidateNever]
        public string ProductName { get; set; } = string.Empty;

        public int CurrentStock { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Quantity must be greater than zero.")]
        [Display(Name = "Quantity to Add")]
        public int QuantityToAdd { get; set; }
    }
}