using System.Text.Json;
using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.Mvc.Controllers
{
    // Relays SSE from the Web API to the browser without revealing the API JWT.
    // This is separate from the existing non-streaming MVC chat controller.
    [Authorize]
    public sealed class AIConversationStreamingController : Controller
    {
        private readonly IAIConversationStreamingApi _streaming;
        private readonly ILogger<AIConversationStreamingController> _logger;

        public AIConversationStreamingController(
            IAIConversationStreamingApi streaming,
            ILogger<AIConversationStreamingController> logger)
        {
            _streaming = streaming;
            _logger = logger;
        }

        // POST /ai/conversations/{id}/stream
        // This MVC route forwards to the protected Web API SSE endpoint.
        // The global AutoValidateAntiforgeryToken filter protects this POST.
        [HttpPost("/ai/conversations/{id:guid}/stream")]
        public async Task<IActionResult> Stream(
            Guid id,
            [FromBody] SendAIConversationMessageForm? form,
            CancellationToken ct)
        {
            // Validate before opening an HTTP streaming response.
            // The Web API also validates the user and conversation owner.
            if (!ModelState.IsValid ||
                form == null ||
                string.IsNullOrWhiteSpace(form.Message) ||
                form.Message.Trim().Length < 2)
            {
                return BadRequest(new
                {
                    message = "Enter a message containing 2 to 4,000 characters."
                });
            }

            try
            {
                // ResponseHeadersRead keeps the Web API response unbuffered.
                using HttpResponseMessage upstream = await _streaming.StreamAsync(
                    id, form.Message.Trim(), ct);

                // Return a normal HTTP error BEFORE starting SSE.
                // Keep API error details private rather than relaying raw JSON.
                if (!upstream.IsSuccessStatusCode)
                {
                    return StatusCode((int)upstream.StatusCode, new
                    {
                        message = "The conversation streaming request was rejected. " +
                                  "Check your login and conversation access."
                    });
                }

                // An unexpected content type is not a valid SSE response.
                if (!string.Equals(
                    upstream.Content.Headers.ContentType?.MediaType,
                    "text/event-stream",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(502, new
                    {
                        message = "The API did not return an SSE stream."
                    });
                }

                // Begin streaming only after checking the upstream headers.
                Response.ContentType = "text/event-stream";
                Response.Headers["Cache-Control"] = "no-cache";
                Response.Headers["X-Accel-Buffering"] = "no";

                try
                {
                    await using Stream source =
                        await upstream.Content.ReadAsStreamAsync(ct);

                    // Copy fragments as they arrive, not the complete reply.
                    // Copying raw bytes preserves the Web API's custom SSE
                    // events: started, text-chunk, completed, and error.
                    byte[] buffer = new byte[4096];
                    int bytesRead;

                    while ((bytesRead = await source.ReadAsync(buffer, ct)) > 0)
                    {
                        await Response.Body.WriteAsync(
                            buffer.AsMemory(0, bytesRead), ct);

                        // Push each received fragment toward the browser.
                        // Neither HttpClient nor MVC waits for the full reply.
                        await Response.Body.FlushAsync(ct);
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // Browser cancelled or disconnected. The API receives
                    // the cancellation token and stops streaming when possible.
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "MVC SSE relay interrupted for {ConversationId}", id);

                    // Once SSE is open, an error is an SSE EVENT, not JSON.
                    // Network failures can prevent even this event arriving.
                    if (!ct.IsCancellationRequested)
                    {
                        try
                        {
                            string data = JsonSerializer.Serialize(new
                            {
                                message = "The streaming connection was interrupted."
                            });
                            await Response.WriteAsync($"event: error\ndata: {data}\n\n", ct);
                            await Response.Body.FlushAsync(ct);
                        }
                        catch (Exception) when (!ct.IsCancellationRequested)
                        {
                            // The client connection is no longer writable.
                            // The original exception has already been logged.
                        }
                    }
                }

                return new EmptyResult();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return new EmptyResult();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Unable to connect to the streaming Web API");
                return StatusCode(503, new
                {
                    message = "Unable to reach the streaming Web API."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    message = "The streaming Web API did not respond in time."
                });
            }
        }
    }
}
