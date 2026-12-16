using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class GenerateEmbeddingRequestDTO
  {
    // Text to be converted into an Embedding.
    [Required(ErrorMessage = "Text is required.")]
    [StringLength(4000, ErrorMessage = "Text cannot exceed 4000 characters.")]
    public string Text { get; set; } = string.Empty;
  }
}
