using CustomerSupport.Application.DTOs.AI;
namespace CustomerSupport.Application.Models
{
  public sealed class InMemorySemanticSearchIndex
  {
    // Stores the customer support questions along with
    // their generated Embeddings and model information.
    // Initially, the collection is empty because we have
    // not yet generated the question Embeddings.
    //
    // The volatile keyword helps different request threads
    // see the latest collection reference when it is replaced.
    private volatile IReadOnlyList<EmbeddingResponseDTO> _items = [];

    // Returns all the previously stored questions
    // along with their generated Embeddings.
    public IReadOnlyList<EmbeddingResponseDTO> GetAll()
    {
      return _items;
    }

    // Stores the newly generated question Embeddings in memory.
    // If the index already contains data, replace the old collection.
    public void Replace(IReadOnlyList<EmbeddingResponseDTO> items)
    {
      // Create a new array containing the generated Embedding objects
      // and replace the existing collection reference.
      _items = items.ToArray();
    }
  }
}

