namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class SemanticSearchResultDTO
  {
    // Represents the original question stored in our application.
    public string Content { get; set; } = string.Empty;

    // Represents the similarity score calculated by comparing
    // the question Embedding with the customer's query Embedding.
    // A higher score generally indicates a more relevant question.
    public double Score { get; set; }
  }
}
