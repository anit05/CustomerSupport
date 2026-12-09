using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Authorize(Roles = "Administrator")]
  [Route("api/ai/jobs")]
  public sealed class AIReportJobsController : ControllerBase
  {
    private readonly IAIReportJobService _service;
    private readonly ILogger<AIReportJobsController> _logger;

    public AIReportJobsController(IAIReportJobService service,
        ILogger<AIReportJobsController> logger)
    {
      _service = service;
      _logger = logger;
    }

    // POST: api/ai/jobs
    [HttpPost]
    [EnableRateLimiting("ai-generation")]
    public async Task<ActionResult<ApiResponse<AIReportJobResponseDTO>>> Submit(
        [FromBody] CreateAIReportJobRequestDTO request, CancellationToken ct)
    {
      var result = await _service.SubmitAsync(request, ct);

      _logger.LogInformation("Job queued. JobId={JobId}, TraceId={TraceId}",
          result.JobId, HttpContext.TraceIdentifier);

      // Return 202 with the URL that the client should poll.
      return AcceptedAtAction(nameof(GetStatus), new { id = result.JobId },
          ApiResponse<AIReportJobResponseDTO>.SuccessResponse(result, "Job queued."));
    }

    // GET: api/ai/jobs?pageNumber=1&pageSize=20
    // Return the current Administrator's job history.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<
        AIReportJobResponseDTO>>>> GetAll(
        CancellationToken ct,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
      var result = await _service.GetAllAsync(pageNumber, pageSize, ct);
      return Ok(ApiResponse<IReadOnlyList<AIReportJobResponseDTO>>
          .SuccessResponse(result));
    }

    // GET: api/ai/jobs/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<AIReportJobResponseDTO>>> GetStatus(
        Guid id, CancellationToken ct)
    {
      var result = await _service.GetAsync(id, ct);
      return Ok(ApiResponse<AIReportJobResponseDTO>.SuccessResponse(result));
    }

    // POST: api/ai/jobs/{id}/cancel
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<AIReportJobResponseDTO>>> Cancel(
        Guid id, CancellationToken ct)
    {
      var result = await _service.CancelAsync(id, ct);
      return Ok(ApiResponse<AIReportJobResponseDTO>
          .SuccessResponse(result, "Cancellation request processed."));
    }
  }
}
