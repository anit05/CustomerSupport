using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.API.Azure
{
  // Accepts sample ticket text for the direct Azure OpenAI demo.
  public sealed class AzureOpenAIDemoRequestDTO
  {
    [Required]
    [MinLength(10)]
    public string TicketText { get; set; } = string.Empty;
  }
}
