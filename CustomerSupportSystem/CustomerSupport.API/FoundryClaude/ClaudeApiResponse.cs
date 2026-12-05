using System.Text.Json.Serialization;

namespace CustomerSupport.API.FoundryClaude
{
  // Represents the JSON response returned by Claude.
  public sealed class ClaudeApiResponse
  {
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("content")]
    public List<ClaudeContentBlock> Content { get; set; } = new();

    [JsonPropertyName("stop_reason")]
    public string? StopReason { get; set; }

    [JsonPropertyName("usage")]
    public ClaudeTokenUsage? Usage { get; set; }
  }

  // Represents an individual content block in Claude's response.
  public sealed class ClaudeContentBlock
  {
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
  }

  // Represents the token usage returned by Claude.
  public sealed class ClaudeTokenUsage
  {
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
  }
}
