using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.ToolCalling
{
    public sealed class AITicketActionRequestDTO
    {
        // Complete instruction supplied by the user.
        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}