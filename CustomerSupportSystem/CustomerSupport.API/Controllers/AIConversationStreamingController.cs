using CustomerSupport.API.Streaming;
using CustomerSupport.Application.DTOs.Conversations;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/conversations")]
  [Authorize]
  public sealed class AIConversationStreamingController : ControllerBase
  {
    // Application service responsible for preparing the conversation,
    // generating AI text, and saving the completed response.
    private readonly IAIConversationStreamingService _streamingService;

    // Used to log errors that occur during streaming.
    private readonly ILogger<AIConversationStreamingController> _logger;

    // ASP.NET Core injects the required dependencies.
    public AIConversationStreamingController(
        IAIConversationStreamingService streamingService,
        ILogger<AIConversationStreamingController> logger)
    {
      _streamingService = streamingService;
      _logger = logger;
    }

    // Streams an AI reply within an existing conversation.
    // POST: /api/ai/conversations/{conversationId}/stream
    [HttpPost("{conversationId:guid}/stream")]
    [EnableRateLimiting("ai-generation")]
    public async Task StreamReply(
        Guid conversationId,
        [FromBody] SendAIMessageRequestDTO request,
        CancellationToken ct)
    {
      // STEP 1: Prepare the conversation before starting SSE.
      // PrepareAsync() performs the following operations:
      // 1. Identifies the authenticated user.
      // 2. Verifies that the conversation belongs to the user.
      // 3. Validates the new message.
      // 4. Retrieves all previous conversation messages.
      // 5. Retrieves eligible saved user preferences.
      // 6. Prepares the complete AI request.

      // We perform these operations before sending any SSE event.
      // If validation fails, our global exception handler
      // can return a normal HTTP error response.
      var prepared = await _streamingService.PrepareAsync(
          conversationId,
          request,
          ct);

      // STEP 2: Configure the HTTP response for SSE.
      // This sets Content-Type to text/event-stream.
      // Instead of returning one complete JSON response,
      // we will send multiple SSE events over the same HTTP response.
      SseEventWriter.Configure(Response);

      try
      {
        // STEP 3: Notify the client that streaming has started.
        // "started" is our custom SSE event name.
        // The client can use this event to display a loading indicator.
        await SseEventWriter.WriteAsync(
            Response,
            "started",
            new { conversationId },
            ct);

        // STEP 4: Receive updates from the streaming service.
        // StreamAsync() returns IAsyncEnumerable<AIStreamEventDTO>.
        //
        // The Application service uses yield return
        // to produce each streaming update.
        //
        // await foreach receives these updates
        // one at a time as they become available.
        await foreach (AIStreamEventDTO update in
            _streamingService.StreamAsync(prepared, ct))
        {
          // STEP 5: Send the current update to the client.
          // During AI generation:
          // update.Type = "text-chunk"
          // update.Text contains the latest generated text.
          //
          // After successful completion and database saving:
          // update.Type = "completed"
          //
          // SseEventWriter converts the update into JSON,
          // writes it to the HTTP response,
          // and flushes the response.
          //
          // This allows the client to receive
          // and display each text fragment gradually.
          await SseEventWriter.WriteAsync(
              Response,
              update.Type,
              update,
              ct);
        }
      }
      catch (Exception ex)
      {
        // STEP 6: Handle unexpected streaming errors.
        // Log the exception on the server.
        // Do not expose internal exception details to the client.
        _logger.LogError(
            ex,
            "AI conversation streaming failed for {ConversationId}.",
            conversationId);

        // Once streaming has started, we cannot replace
        // the SSE response with a normal JSON error response.
        //
        // Instead, try to notify the client using our custom "error" SSE event.
        if (!ct.IsCancellationRequested)
        {
          try
          {
            await SseEventWriter.WriteAsync(
                Response,
                "error",
                new
                {
                  message = "Streaming could not finish."
                },
                ct);
          }
          catch (OperationCanceledException)
          {
            // The request was cancelled while
            // attempting to send the error event.
          }
        }
      }
    }
  }
}
