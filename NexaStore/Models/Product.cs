using System.ComponentModel.DataAnnotations;

namespace NexaStore.Models
{
    public class Product : IValidatableObject
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string ImageUrl { get; set; } = string.Empty;


        [Range(typeof(decimal), "0.01", "999999.99")]
        public decimal Price { get; set; }

        [Range(typeof(decimal), "0.01", "999999.99")]
        public decimal? DiscountPrice { get; set; }

        public DateTime? DiscountStartDate { get; set; }

        public DateTime? DiscountEndDate { get; set; }


        [Range(0, int.MaxValue)]
        public int StockQuantity { get; set; }
        public bool IsHidden { get; set; } = false;
        public bool IsDeleted { get; set; } = false;


        public string Specifications { get; set; } = string.Empty;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;


        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            bool hasDiscount = DiscountPrice.HasValue ||
                               DiscountStartDate.HasValue ||
                               DiscountEndDate.HasValue;

            if (!hasDiscount)
                yield break;

            if (!DiscountPrice.HasValue ||
                !DiscountStartDate.HasValue ||
                !DiscountEndDate.HasValue)
            {
                yield return new ValidationResult(
                    "All discount fields must be provided.");

                yield break;
            }

            if (DiscountPrice.Value >= Price)
            {
                yield return new ValidationResult(
                    "Discount price must be lower than the original price.");
            }

            if (DiscountEndDate.Value <= DiscountStartDate.Value)
            {
                yield return new ValidationResult(
                    "Discount end date must be after the start date.");
            }

            if (DiscountEndDate.Value - DiscountStartDate.Value
                > TimeSpan.FromDays(7))
            {
                yield return new ValidationResult(
                    "Discount cannot exceed seven days.");
            }
        }
    }
}