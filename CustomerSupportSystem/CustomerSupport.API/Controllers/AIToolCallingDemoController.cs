using CustomerSupport.API.Models;
using CustomerSupport.API.ToolCalling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/tools-demo")]
  [Authorize]
  public sealed class AIToolCallingDemoController : ControllerBase
  {
    private readonly AIToolCallingDemoService _service;

    public AIToolCallingDemoController(AIToolCallingDemoService service)
    {
      _service = service;
    }

    // POST: api/ai/tools-demo/ask
    [HttpPost("ask")]
    public async Task<ActionResult<ApiResponse<string>>> Ask(
        [FromBody] ToolCallingDemoRequestDTO request,
        CancellationToken ct)
    {
      // Send the customer's question to our AI service.
      // The service handles the AI request and any tool calls.
      string answer = await _service.AskAsync(request.Message, ct);

      // Return the final AI response as JSON.
      return Ok(ApiResponse<string>.SuccessResponse(answer));
    }
  }
}
