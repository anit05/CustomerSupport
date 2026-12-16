namespace CustomerSupport.Application.DTOs.AI
{
  public sealed class SemanticSearchResultDTO
  {
    // Unique identifier of the Vector Record.
    public Guid Id { get; set; }

    // Primary key of the original SQL Server record.
    public int SourceId { get; set; }

    // Name of the original SQL Server table.
    public string SourceTable { get; set; } = string.Empty;

    // Business category of the matching record.
    public string Category { get; set; } = string.Empty;

    // FAQ Question or Knowledge Base Article Title.
    public string Title { get; set; } = string.Empty;

    // FAQ Answer or Knowledge Base Article Content.
    public string Content { get; set; } = string.Empty;

    // Cosine Similarity score between the Query Embedding
    // and the stored Embedding.
    public double Score { get; set; }
  }
}
