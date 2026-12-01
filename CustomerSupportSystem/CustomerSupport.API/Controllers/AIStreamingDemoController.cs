using CustomerSupport.API.Streaming;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/stream-demo")]
  [Authorize]
  public sealed class AIStreamingDemoController : ControllerBase
  {
    // Service responsible for generating streaming AI text.
    private readonly IAIStreamingDemoService _service;

    // Used to log errors that occur during AI streaming.
    private readonly ILogger<AIStreamingDemoController> _logger;

    // ASP.NET Core injects the service and logger through DI.
    public AIStreamingDemoController(
        IAIStreamingDemoService service,
        ILogger<AIStreamingDemoController> logger)
    {
      _service = service;
      _logger = logger;
    }

    // Receives a user message and streams the AI-generated reply.
    // POST: /api/ai/stream-demo/reply
    [HttpPost("reply")]
    public async Task Reply(
        [FromBody] AIStreamingDemoRequestDTO request,
        CancellationToken ct)
    {
      // STEP 1: Configure the HTTP response for SSE.
      // This sets Content-Type to text/event-stream.
      // Unlike our normal APIs, we will not return
      // one complete ApiResponse<T> object.
      //
      // Instead, we will write multiple SSE events
      // to the same HTTP response.
      SseEventWriter.Configure(Response);

      try
      {
        // STEP 2: Notify the client that streaming has started.
        // "started" is our custom SSE event name.
        // The client can use it to show a loading indicator.
        // SseEventWriter converts the data into JSON,
        // writes the SSE event, and flushes the response.
        await SseEventWriter.WriteAsync(
            Response,
            "started",
            new { message = "Generating AI reply" },
            ct);

        // STEP 3: Receive AI-generated text fragments.
        // StreamAsync() sends the user's message to the
        // currently configured AI provider.
        //
        // It returns IAsyncEnumerable<string>, allowing
        // us to receive multiple text fragments asynchronously.
        await foreach (string text in
            _service.StreamAsync(request.Message, ct))
        {
          // STEP 4: Send the current text fragment to the client.
          // "text-chunk" is our custom SSE event name.
          // Example:
          // First fragment:  "Your payment "
          // Second fragment: "is currently "
          // Third fragment:  "being processed."

          // Each fragment is written and flushed separately.
          // The client can display the response gradually.
          // The HTTP connection remains open so the next
          // text fragment can be sent through the same response.
          await SseEventWriter.WriteAsync(
              Response,
              "text-chunk",
              new { text },
              ct);
        }

        // STEP 5: Notify the client that streaming has finished.
        // The await foreach loop ends when the AI provider
        // has no more updates to generate.
        // Send a "completed" event so the client knows
        // that the complete response has been generated.
        // The client can now stop its loading indicator.
        await SseEventWriter.WriteAsync(
            Response,
            "completed",
            new { message = "Streaming finished" },
            ct);
      }
      catch (Exception ex)
      {
        // STEP 6: Handle unexpected streaming errors.
        // Log the complete exception on the server
        _logger.LogError(ex, "AI streaming demo failed.");

        // Once SSE response data has been sent,
        // we should not try to return a normal
        // JSON error response using BadRequest() or StatusCode().

        // Instead, attempt to send an SSE "error" event.
        // The client receives a simple message.
        // We do not expose internal exception details.
        if (!ct.IsCancellationRequested)
        {
          await SseEventWriter.WriteAsync(
              Response,
              "error",
              new { message = "Streaming could not finish." },
              ct);
        }
      }
    }
  }
}
