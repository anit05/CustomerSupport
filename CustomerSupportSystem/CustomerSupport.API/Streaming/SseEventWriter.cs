using System.Text.Json;
using System.Text.Json.Serialization;

namespace CustomerSupport.API.Streaming
{
  // Helper class used to send Server-Sent Events (SSE).
  // streaming controllers will reuse these methods.
  public static class SseEventWriter
  {
    // Configure how event data is converted into JSON.
    private static readonly JsonSerializerOptions JsonOptions = new(
        JsonSerializerDefaults.Web)
    {
      // Do not include properties whose values are null.
      DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // Configures the HTTP response before streaming begins.
    public static void Configure(HttpResponse response)
    {
      // Tell the client that the response contains SSE events.
      // This is the required content type for SSE.
      response.ContentType = "text/event-stream";
    }

    // Writes a single named SSE event to the HTTP response.
    public static async Task WriteAsync(
        HttpResponse response,
        string eventName,
        object data,
        CancellationToken ct)
    {
      // STEP 1: Convert the event data into a JSON string.
      // Example input:
      // new { text = "Hello" }
      // JSON output:
      // {"text":"Hello"}
      string json = JsonSerializer.Serialize(data, JsonOptions);

      // STEP 2: Prepare the SSE event format.
      // event: Specifies the custom SSE event name.
      // data:  Contains the JSON data sent to the client.

      // \n represents a new line.
      // \n\n adds a blank line to mark the end of the event.

      // Example:
      // event: text-chunk
      // data: {"text":"Hello"}
      string formatted =
          $"event: {eventName}\n" +
          $"data: {json}\n\n";

      // STEP 3: Write the SSE event to the HTTP response.
      // This writes the formatted event into the HTTP response body.
      // For example:
      // event: text-chunk
      // data: {"text":"Hello"}

      // The HTTP response is not completed after this operation.
      // Therefore, we can continue writing more SSE events
      // to the same HTTP response as the AI generates more text.
      await response.WriteAsync(formatted, ct);

      // STEP 4: Flush the response so the client can receive the event.
      // FlushAsync() asks the response stream to send any buffered
      // data toward the client without waiting for more events.

      // For example, when the AI generates "Hello", we want the
      // client to receive "Hello" immediately rather than waiting
      // until the AI finishes generating the complete answer.

      // FlushAsync() does not close the HTTP response.
      // We can continue writing and flushing additional SSE events.
      await response.Body.FlushAsync(ct);
    }
  }
}
