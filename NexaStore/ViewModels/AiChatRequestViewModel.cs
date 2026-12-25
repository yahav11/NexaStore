using System.ComponentModel.DataAnnotations;

namespace NexaStore.ViewModels
{
    public class AiChatRequestViewModel
    {
        [Required(ErrorMessage = "Please enter a question.")]
        [StringLength(1000,
            ErrorMessage = "The question cannot exceed 1000 characters.")]
        public string Question { get; set; } = string.Empty;
    }
}