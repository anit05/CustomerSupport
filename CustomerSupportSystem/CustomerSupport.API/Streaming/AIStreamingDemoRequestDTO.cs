using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.API.Streaming
{
  public sealed class AIStreamingDemoRequestDTO
  {
    // Required user input containing between 2 and 2000 characters.
    [Required]
    [StringLength(2000, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;
  }
}
