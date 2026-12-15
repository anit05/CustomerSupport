using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/semantic-search")]
  [Authorize(Roles = "Administrator,SupportExecutive")]
  [EnableRateLimiting("ai-generation")]
  public sealed class SemanticSearchController : ControllerBase
  {
    // Used to build the search index and perform Semantic Search.
    private readonly ISemanticSearchService _service;

    // Receive the Semantic Search Service through constructor injection.
    public SemanticSearchController(ISemanticSearchService service)
    {
      _service = service;
    }

    // POST: api/ai/semantic-search/build-index
    // Generates and stores Embeddings for the predefined questions.
    [HttpPost("build-index")]
    public async Task<ActionResult<ApiResponse<int>>> BuildIndex(
        CancellationToken cancellationToken)
    {
      // Call the Application Service to generate Embeddings
      // for all predefined questions and store them in memory.
      // The method returns the number of questions indexed.
      int count = await _service.BuildIndexAsync(cancellationToken);

      // Return HTTP 200 OK along with the total number of
      // questions successfully stored in the search index.
      return Ok(ApiResponse<int>.SuccessResponse(
          count, "Index built successfully."));
    }

    // POST: api/ai/semantic-search/search
    // Searches the previously indexed customer support questions.
    [HttpPost("search")]
    public async Task<ActionResult<
        ApiResponse<IReadOnlyList<SemanticSearchResultDTO>>>> Search(
            SemanticSearchRequestDTO request,
            CancellationToken cancellationToken)
    {
      // Retrieve the customer's search query from the Request DTO
      // and pass it to the Application Service.
      //
      // The service generates the query Embedding, compares it
      // with stored question Embeddings, calculates similarity scores,
      // filters the questions, and returns the ranked results.
      IReadOnlyList<SemanticSearchResultDTO> results =
          await _service.SearchAsync(request, cancellationToken);

      // Return HTTP 200 OK along with the ranked questions
      // and their similarity scores using our application's
      // standard ApiResponse format.
      return Ok(ApiResponse<IReadOnlyList<SemanticSearchResultDTO>>
          .SuccessResponse(
              results, "Search completed successfully."));
    }
  }
}

