using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class GenerateBatchEmbeddingsRequestDTO
  {
    // Each input produces a separate Embedding.
    [Required(ErrorMessage = "Texts are required.")]
    [MinLength(1, ErrorMessage = "At least one text is required.")]
    [MaxLength(20, ErrorMessage = "A maximum of 20 texts is allowed.")]
    public string[] Texts { get; set; } = [];
  }
}

