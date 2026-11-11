using CustomerSupport.API.Azure;
using CustomerSupport.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/azure-demo")]
  [Authorize(Roles = "Administrator,SupportExecutive")]
  public sealed class AzureOpenAIDemoController : ControllerBase
  {
    private readonly AzureOpenAIDemoService _service;
    public AzureOpenAIDemoController(AzureOpenAIDemoService service)
    {
      _service = service;
    }

    // POST: api/ai/azure-demo/summarize
    [HttpPost("summarize")]
    public async Task<ActionResult<ApiResponse<AzureOpenAIDemoResponseDTO>>> Summarize(
        [FromBody] AzureOpenAIDemoRequestDTO request)
    {
      // Call the service to summarize the customer ticket.
      // request.TicketText contains the customer's complaint.
      AzureOpenAIDemoResponseDTO result = await _service.SummarizeAsync(
          request.TicketText);

      // Create a successful response using our ApiResponse<T> class.
      return Ok(ApiResponse<AzureOpenAIDemoResponseDTO>.SuccessResponse(
          result,
          "Azure OpenAI demo summary generated."));
    }
  }
}

