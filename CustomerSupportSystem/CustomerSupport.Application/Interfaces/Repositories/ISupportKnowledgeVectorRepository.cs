using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.Models;
namespace CustomerSupport.Application.Interfaces.Repositories
{
  public interface ISupportKnowledgeVectorRepository
  {
    // Checks whether the configured Vector Collection exists.
    Task<bool> IndexExistsAsync(CancellationToken cancellationToken = default);

    // Inserts new Vector Records or updates existing records.
    // Creates the Collection if it does not already exist.
    Task UpsertAsync(
        IReadOnlyList<SupportKnowledgeEmbedding> records,
        CancellationToken cancellationToken = default);

    // Performs Vector Similarity Search.
    // sourceTable: Optional filter based on the original table.
    // Examples: FAQs or KnowledgeBaseArticles.
    //
    // category: Optional filter based on the business category.
    // Examples: CRM Application, ECommerce Application, Accounting Application, HR Application.
    //
    // If both filters are null, search across all stored records.
    Task<IReadOnlyList<SemanticSearchResultDTO>> SearchAsync(
        ReadOnlyMemory<float> queryVector,
        int maximumResults,
        double minimumSimilarityScore,
        string? sourceTable = null,
        string? category = null,
        CancellationToken cancellationToken = default);
  }
}
