namespace CustomerSupport.Infrastructure.Entities.VectorData
{
  public sealed class SupportKnowledgeVectorRecord
  {
    // Unique identifier of the Qdrant Point.
    public Guid Id { get; set; }

    // Primary key of the original SQL Server record.
    public int SourceId { get; set; }

    // Original SQL Server table name.
    public string SourceTable { get; set; } = string.Empty;

    // Business category used for Metadata Filtering.
    public string Category { get; set; } = string.Empty;

    // FAQ Question or Knowledge Base Article Title.
    public string Title { get; set; } = string.Empty;

    // FAQ Answer or Knowledge Base Article Content.
    public string Content { get; set; } = string.Empty;

    // Generated Embedding used for Vector Similarity Search.
    public ReadOnlyMemory<float> Embedding { get; set; }
  }
}
