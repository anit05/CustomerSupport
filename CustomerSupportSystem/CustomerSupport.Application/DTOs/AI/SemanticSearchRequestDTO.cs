using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class SemanticSearchRequestDTO
  {
    // Represents the search text entered by the customer.
    // Example: "I am unable to log in."

    // Ensure that the search query is not null, empty, or contains only whitespace.
    [Required(ErrorMessage = "Search query is required.")]

    // Restrict the search query to a maximum of 4000 characters.
    [StringLength(4000, ErrorMessage = "Search query cannot exceed 4000 characters.")]
    public string Query { get; set; } = string.Empty;
  }
}
