namespace CustomerSupport.Application.Configurations
{
  public sealed class VectorStoreSettings
  {
    // Specifies the configuration section name
    // from which the Vector Store settings will be loaded.
    public const string SectionName = "VectorStore";

    // Specifies the Vector Database provider.
    // Examples: Qdrant, SQL Server, or Azure AI Search.
    public string Provider { get; set; } = string.Empty;

    // Specifies the Collection where we will store
    // the FAQ and Knowledge Base Article Vector Records.
    public string CollectionName { get; set; } = string.Empty;

    // Specifies the expected Embedding provider.
    // Examples: OpenAI, Ollama, or Foundry.
    public string EmbeddingProvider { get; set; } = string.Empty;

    // Specifies the expected Embedding Model or deployment.
    public string EmbeddingModel { get; set; } = string.Empty;

    // Specifies the number of numerical values
    // that each Embedding must contain.
    public int Dimensions { get; set; }

    // Specifies the maximum number of matching records
    // returned when performing Semantic Search.
    public int MaximumResults { get; set; } = 3;

    // Specifies the minimum acceptable Cosine Similarity score.
    // The default value accepts the entire valid score range.
    public double MinimumSimilarityScore { get; set; } = -1.0;
  }
}
