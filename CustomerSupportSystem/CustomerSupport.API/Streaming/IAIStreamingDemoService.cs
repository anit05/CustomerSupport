namespace CustomerSupport.API.Streaming
{
  // Defines the operations required for our AI streaming demo.
  public interface IAIStreamingDemoService
  {
    // Sends a message to the selected AI model
    // and produces the generated response in smaller text fragments.
    //
    // message:
    // The question or message entered by the user.
    //
    // ct:
    // Cancellation token used to stop the streaming operation
    // when the request is cancelled or the client disconnects.
    //
    // IAsyncEnumerable<string>:
    // Allows the caller to receive multiple string values
    // asynchronously, one at a time.
    IAsyncEnumerable<string> StreamAsync(string message, CancellationToken ct);
  }
}

