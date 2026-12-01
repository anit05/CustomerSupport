using CustomerSupport.API.FoundryClaude;
using CustomerSupport.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/foundry-claude-demo")]
  [Authorize(Roles = "Administrator,SupportExecutive")]
  public sealed class FoundryClaudeDemoController : ControllerBase
  {
    private readonly FoundryClaudeDemoService _service;

    // Dependency Injection supplies the HTTP demo service.
    public FoundryClaudeDemoController(FoundryClaudeDemoService service)
    {
      _service = service;
    }

    // POST api/ai/foundry-claude-demo/summarize
    [HttpPost("summarize")]
    public async Task<ActionResult<ApiResponse<FoundryClaudeDemoResponseDTO>>> Summarize(
        [FromBody] FoundryClaudeDemoRequestDTO request,
        CancellationToken cancellationToken)
    {
      // The DTO supplies the ticket text; the service calls Claude.
      FoundryClaudeDemoResponseDTO result = await _service.SummarizeAsync(
          request.TicketText,
          cancellationToken);

      // Return our standard success wrapper and HTTP 200 OK.
      return Ok(ApiResponse<FoundryClaudeDemoResponseDTO>.SuccessResponse(
          result,
          "Claude Foundry demo summary generated."));
    }
  }
}
