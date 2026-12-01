using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.API.ToolCalling
{
  public sealed class ToolCallingDemoRequestDTO
  {
    // The question submitted by the customer.
    // Example: "What is 125 plus 375?"
    [Required]
    [StringLength(1000, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;
  }
}


