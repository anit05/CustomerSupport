using System.ComponentModel.DataAnnotations;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class CreateAIConversationForm
    {
        [StringLength(150, ErrorMessage = "Enter a title of 150 characters or fewer.")]
        public string? Title { get; set; }
    }
}
