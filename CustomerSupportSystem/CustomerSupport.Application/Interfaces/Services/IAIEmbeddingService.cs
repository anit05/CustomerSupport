using CustomerSupport.Application.DTOs.AI;
namespace CustomerSupport.Application.Interfaces.Services
{
  public interface IAIEmbeddingService
  {
    // Generates an Embedding for a single text input.
    // Returns an EmbeddingResponseDTO containing the generated
    // vector, provider name, model name, and dimensions.
    // The CancellationToken allows the caller to cancel the operation.
    Task<EmbeddingResponseDTO> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default);

    // Generates a separate Embedding for each text in the collection.
    // IReadOnlyList<string> represents the collection of input texts.
    // Returns a read-only collection of EmbeddingResponseDTO objects,
    // where each object represents an Embedding for one input text.
    // The CancellationToken allows the caller to cancel the operation.
    Task<IReadOnlyList<EmbeddingResponseDTO>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);
  }
}
