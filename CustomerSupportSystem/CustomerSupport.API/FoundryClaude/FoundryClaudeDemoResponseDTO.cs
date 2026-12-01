namespace CustomerSupport.API.FoundryClaude
{
  // Fields returned to the caller after the Claude API responds.
  public sealed class FoundryClaudeDemoResponseDTO
  {
    // The deployment we sent in the request's model field.
    public string DeploymentName { get; set; } = string.Empty;

    // Actual model identifier returned by the Claude API.
    public string? ModelName { get; set; }

    // AI-generated customer ticket summary.
    public string Summary { get; set; } = string.Empty;

    // Example: end_turn or max_tokens.
    public string? StopReason { get; set; }

    // Tokens consumed by the request and generated in the response.
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
  }
}
