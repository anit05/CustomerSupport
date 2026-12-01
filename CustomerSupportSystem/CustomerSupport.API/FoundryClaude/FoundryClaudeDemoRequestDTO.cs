using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.API.FoundryClaude
{
  // Data accepted by our direct Claude demonstration endpoint.
  public sealed class FoundryClaudeDemoRequestDTO
  {
    // A ticket description is required for summarization.
    [Required]
    [MinLength(10)]
    [MaxLength(5000)]
    public string TicketText { get; set; } = string.Empty;
  }
}
