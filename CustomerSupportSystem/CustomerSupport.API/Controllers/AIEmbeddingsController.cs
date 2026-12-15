using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/embeddings")]
  [Authorize(Roles = "Administrator,SupportExecutive")]
  [EnableRateLimiting("ai-generation")]
  public sealed class AIEmbeddingsController : ControllerBase
  {
    // Used to generate Embeddings without depending on any specific AI provider.
    private readonly IAIEmbeddingService _embeddingService;

    // Receive the Embedding Service through constructor injection.
    public AIEmbeddingsController(IAIEmbeddingService embeddingService)
    {
      _embeddingService = embeddingService;
    }

    // POST: api/ai/embeddings/generate
    // Generates an Embedding for a single text input.
    [HttpPost("generate")]
    public async Task<ActionResult<ApiResponse<EmbeddingResponseDTO>>> Generate(
            GenerateEmbeddingRequestDTO request,
            CancellationToken cancellationToken)
    {
      // Pass the input text to the Application Service
      // to generate an Embedding using the configured provider.
      // Pass the CancellationToken to support request cancellation.
      EmbeddingResponseDTO result = await _embeddingService.GenerateAsync(
              request.Text, cancellationToken);

      // Return HTTP 200 OK along with the generated Embedding
      // using our application's standard ApiResponse format.
      return Ok(ApiResponse<EmbeddingResponseDTO>.SuccessResponse(
          result, "Embedding generated successfully."));
    }

    // POST: api/ai/embeddings/generate-batch
    // Generates a separate Embedding for each text in the collection.
    [HttpPost("generate-batch")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmbeddingResponseDTO>>>>
        GenerateBatch(
            GenerateBatchEmbeddingsRequestDTO request,
            CancellationToken cancellationToken)
    {
      // Pass the collection of input texts to the Application Service.
      // Each input text produces a separate Embedding.
      // The service returns a read-only list of Embedding Response DTOs.
      IReadOnlyList<EmbeddingResponseDTO> results =
          await _embeddingService.GenerateBatchAsync(
              request.Texts, cancellationToken);

      // Return HTTP 200 OK along with all generated Embeddings
      // using our application's standard ApiResponse format.
      return Ok(ApiResponse<IReadOnlyList<EmbeddingResponseDTO>>
          .SuccessResponse(
              results, "Embeddings generated successfully."));
    }
  }
}
