namespace CustomerSupport.Application.Models
{
  public sealed class SupportKnowledgeEmbedding
  {
    // Unique identifier of the record in the Vector Database.
    public Guid Id { get; set; }

    // Primary key of the original record in SQL Server.
    public int SourceId { get; set; }

    // Name of the original SQL Server table.
    // Examples: FAQs, KnowledgeBaseArticles.
    public string SourceTable { get; set; } = string.Empty;

    // Stores the name of the product associated with the
    // FAQ or Knowledge Base Article.
    //
    // Examples: CRM Application, ECommerce Application,
    // Accounting Application, and HR Application.
    //
    // If the record is not associated with any product,
    // store "General" as the default Category.
    //
    // This property is used for product-specific Metadata Filtering.
    public string Category { get; set; } = string.Empty;

    // FAQ Question or Knowledge Base Article Title.
    public string Title { get; set; } = string.Empty;

    // FAQ Answer or Knowledge Base Article Content.
    public string Content { get; set; } = string.Empty;

    // Numerical representation of Title and Content
    // generated using the configured Embedding Model.
    public ReadOnlyMemory<float> Embedding { get; set; }
  }
}

