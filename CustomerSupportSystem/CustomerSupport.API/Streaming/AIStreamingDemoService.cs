using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;
namespace CustomerSupport.API.Streaming
{
  // Implements AI response streaming using Microsoft.Extensions.AI.
  // Works with the AI provider selected in our existing application.
  public sealed class AIStreamingDemoService : IAIStreamingDemoService
  {
    // Existing provider used to obtain the configured AI client.
    private readonly IAIChatClientProvider _provider;

    // ASP.NET Core injects the provider through Dependency Injection.
    public AIStreamingDemoService(IAIChatClientProvider provider)
    {
      _provider = provider;
    }

    // Generates an AI response and returns text fragments
    // asynchronously as they become available.
    public async IAsyncEnumerable<string> StreamAsync(
        string message,
        [EnumeratorCancellation] CancellationToken ct)
    {
      // STEP 1: Retrieve the currently configured AI client.
      // Example: OpenAI, Azure OpenAI, Ollama, or Foundry Claude.
      //
      // IChatClient is provider-independent, so we do not need
      // separate streaming implementations for each provider.
      IChatClient client = _provider.GetClient();

      // STEP 2: Send the user's message to the AI model.
      //
      // GetStreamingResponseAsync() generates a streaming response
      // instead of waiting for one complete ChatResponse.
      //
      // It returns IAsyncEnumerable<ChatResponseUpdate>.
      // Each ChatResponseUpdate may contain newly generated text
      // or other information returned by the AI provider.
      //
      // await foreach waits asynchronously for each new update.
      // The loop continues until the provider finishes streaming.
      await foreach (ChatResponseUpdate update in
          client.GetStreamingResponseAsync(
              message,
              cancellationToken: ct))
      {
        // STEP 3: Check whether the update contains text.
        if (!string.IsNullOrEmpty(update.Text))
        {
          // STEP 4: Return the current text fragment.
          // yield return makes this fragment available
          // immediately to the caller.

          // It does not finish the StreamAsync() method.
          // When the caller requests another fragment,
          // execution resumes and the loop continues.

          // Example:
          // First update:  "Your payment "
          // Second update: "is currently "
          // Third update:  "being processed."
          yield return update.Text;
        }
      }
    }
  }
}

