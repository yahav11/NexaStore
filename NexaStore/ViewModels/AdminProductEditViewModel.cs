using System.ComponentModel.DataAnnotations;

namespace NexaStore.ViewModels
{
    public class AdminProductEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Image URL")]
        public string ImageUrl { get; set; } = string.Empty;

        public string? Specifications { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
    }
}