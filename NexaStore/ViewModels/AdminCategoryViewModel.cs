using System.ComponentModel.DataAnnotations;

namespace NexaStore.ViewModels
{
    public class AdminCategoryViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter a category name.")]
        [StringLength(100)]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = string.Empty;
    }
}