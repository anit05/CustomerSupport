using CustomerSupport.Application.DTOs.AI;

namespace CustomerSupport.Application.Interfaces.Services
{
  public interface ISemanticSearchService
  {
    // Builds or updates the persistent Vector Search index.
    Task<int> BuildIndexAsync(CancellationToken cancellationToken = default);

    // Performs Semantic Search with optional Metadata Filters.
    Task<IReadOnlyList<SemanticSearchResultDTO>> SearchAsync(
        SemanticSearchRequestDTO semanticSearchRequestDTO,
        CancellationToken cancellationToken = default);
  }
}
