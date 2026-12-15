namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class EmbeddingResponseDTO
  {
    // Position of the input text in the request.
    public int Index { get; set; }

    // Original text supplied by the client.
    public string Text { get; set; } = string.Empty;

    // Selected provider, such as OpenAI or Ollama.
    public string Provider { get; set; } = string.Empty;

    // Configured model name or deployment name.
    public string Model { get; set; } = string.Empty;

    // Number of values returned in the vector.
    public int Dimensions { get; set; }

    // Actual numerical representation of the input.
    public float[] Vector { get; set; } = [];
  }
}
