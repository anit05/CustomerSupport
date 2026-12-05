using System.ComponentModel.DataAnnotations;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class SendAIConversationMessageForm
    {
        [Required(ErrorMessage = "Enter a message to continue your conversation.")]
        [StringLength(4000, MinimumLength = 2,
            ErrorMessage = "Messages must contain between 2 and 4,000 characters.")]
        public string Message { get; set; } = string.Empty;
    }
}
