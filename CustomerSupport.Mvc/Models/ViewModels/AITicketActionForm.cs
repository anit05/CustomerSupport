using System.ComponentModel.DataAnnotations;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class AITicketActionForm
    {
        [Required(ErrorMessage = "Enter a complete ticket instruction.")]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}
