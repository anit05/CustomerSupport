using CustomerSupport.Application.Exceptions;
using System.Text;
using System.Text.Json;

namespace CustomerSupport.API.FoundryClaude
{
  // This service communicates directly with the Claude Messages API
  // hosted in Microsoft Foundry using HttpClient.
  public sealed class FoundryClaudeDemoService
  {
    // HttpClient sends HTTP requests to the Claude inference endpoint.
    private readonly HttpClient _httpClient;

    // IConfiguration reads application settings from appsettings.json,
    // User Secrets, and other configured sources.
    private readonly IConfiguration _configuration;

    // ILogger records useful diagnostic information and errors.
    private readonly ILogger<FoundryClaudeDemoService> _logger;

    // Constructor receives the required dependencies through
    // ASP.NET Core Dependency Injection.
    public FoundryClaudeDemoService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<FoundryClaudeDemoService> logger)
    {
      // Store the injected HttpClient for sending HTTP requests.
      _httpClient = httpClient;

      // Store the injected configuration for reading Foundry settings.
      _configuration = configuration;

      // Store the injected logger for recording request failures.
      _logger = logger;
    }

    // Accepts customer ticket text and generates a summary using Claude.
    // Task<T> represents an asynchronous operation that returns T.
    // CancellationToken allows the operation to be cancelled.
    public async Task<FoundryClaudeDemoResponseDTO> SummarizeAsync(
        string ticketText,
        CancellationToken cancellationToken)
    {
      // STEP 1: Read Microsoft Foundry configuration settings.

      // Read the Claude Messages API endpoint from configuration.
      // The endpoint identifies where the HTTP request must be sent.
      // The ?? operator throws an exception if the setting is null.
      string endpoint = _configuration["FoundryClaude:Endpoint"]
          ?? throw new InvalidOperationException("FoundryClaude:Endpoint is missing.");

      // Read the name of the deployed Claude model.
      // This is our deployment name, not the underlying model ID.
      string deployment = _configuration["FoundryClaude:Deployment"]
          ?? throw new InvalidOperationException("FoundryClaude:Deployment is missing.");

      // Read the Microsoft Foundry API key from configuration.
      // During local development, the key is stored in User Secrets.
      // The API key is required to authenticate our HTTP request.
      string apiKey = _configuration["FoundryClaude:ApiKey"]
          ?? throw new InvalidOperationException("FoundryClaude:ApiKey is missing.");

      // STEP 2: Prepare the request body for Claude Messages API.

      // Create an anonymous C# object containing the request details.
      // JsonSerializer will convert this object into JSON.
      var requestBody = new
      {
        // Specify which deployed Claude model should process the request.
        // Example: customer-support-claude-summary
        model = deployment,

        // Set the maximum number of output tokens Claude can generate.
        // This does not mean Claude will always generate 250 tokens.
        max_tokens = 250,

        // Provide system-level instructions to guide Claude's behavior.
        // These instructions tell Claude how to summarize the ticket.
        // Claude's Messages API accepts system as a top-level property.
        system = "Summarize the customer ticket in 2-3 sentences. " +
                   "Use only the provided facts. " +
                   "Do not claim that an issue is already resolved.",

        // Provide the conversation messages sent to Claude.
        // messages is an array because the API supports multiple messages.
        messages = new[]
          {
                    new
                    {
                        // Identify this message as input from the user.
                        role = "user",

                        // Send the customer complaint as the message content.
                        content = ticketText
                    }
                }
      };

      // STEP 3: Convert the C# request object into JSON.

      // Serialize the anonymous C# object into a JSON string.
      // The JSON string will be sent in the HTTP request body.
      string json = JsonSerializer.Serialize(requestBody);

      // STEP 4: Create and configure the HTTP POST request.

      // Create an HTTP request using the POST method.
      // endpoint contains the Claude Messages API URL.
      // using ensures the request is disposed after this method finishes.
      using var request = new HttpRequestMessage(
          HttpMethod.Post,
          endpoint);

      // Add the API key to the x-api-key HTTP header.
      // Microsoft Foundry uses this header to authenticate
      // key-based Claude Messages API requests.
      request.Headers.Add("x-api-key", apiKey);

      // Specify the version of the Anthropic Messages API.
      // This header tells the service which API contract we are using.
      // URL to check the version https://platform.claude.com/docs/en/api/versioning
      request.Headers.Add(
          "anthropic-version",
          "2023-06-01");

      // Create the HTTP request content using the JSON string.
      // Encoding.UTF8 specifies the character encoding.
      // application/json identifies the request body as JSON.
      // StringContent stores the JSON as bytes, allowing HttpClient
      // to calculate and send the required Content-Length header.
      request.Content = new StringContent(
          json,
          Encoding.UTF8,
          "application/json");

      // STEP 5: Send the request to Claude in Microsoft Foundry.

      // Send the HTTP POST request asynchronously using HttpClient.
      // await waits for the response without blocking the thread.
      // cancellationToken allows cancellation of the HTTP operation.
      // HttpResponseMessage contains the status code, headers,
      // and response body returned by Microsoft Foundry.
      using HttpResponseMessage response =
          await _httpClient.SendAsync(
              request,
              cancellationToken);

      // STEP 6: Check whether the HTTP request succeeded.

      // IsSuccessStatusCode is true for HTTP status codes 200-299.
      // If Claude returns an unsuccessful status, handle the error.
      if (!response.IsSuccessStatusCode)
      {
        // Record the HTTP status code for troubleshooting.
        // Do not log the API key or customer's ticket text.
        // Example: HTTP 400, 401, 403, or 429.
        _logger.LogWarning(
            "Claude Foundry demo returned HTTP {StatusCode}.",
            (int)response.StatusCode);

        // Throw our application's custom AIException.
        // The Global Exception Handler can process this exception
        // and return a standardized error response to the client.
        throw new AIException(
            "Claude in Microsoft Foundry could not summarize the ticket.");
      }

      // STEP 7: Read the JSON response returned by Claude.

      // Read the HTTP response body as a stream.
      // A stream allows JSON data to be processed without first
      // converting the complete response into a C# string.
      await using var responseStream =
          await response.Content.ReadAsStreamAsync(cancellationToken);

      // STEP 8: Convert the JSON response into a C# object.

      // Deserialize the JSON stream into ClaudeApiResponse.
      // DeserializeAsync<T> reads JSON and creates a C# object of type T.
      // The result may be null if the JSON contains a null value.
      ClaudeApiResponse? claudeResponse =
          await JsonSerializer.DeserializeAsync<ClaudeApiResponse>(
              responseStream,
              cancellationToken: cancellationToken);

      // Check whether deserialization returned a valid object.
      if (claudeResponse == null)
      {
        // Stop processing if no valid response object was created.
        throw new AIException("Claude returned an invalid response.");
      }

      // STEP 9: Extract the AI-generated text from Claude's response.

      // Create a list to collect generated text.
      // Claude returns content as an array of content blocks.
      // Some blocks may contain text, while others may have
      // different types depending on the model's capabilities.
      var textParts = new List<string>();

      // Read each content block returned by Claude.
      // If Content is null, use an empty list to avoid an exception.
      foreach (ClaudeContentBlock block in claudeResponse.Content)
      {
        // Check whether the current block is a text block.
        // Also verify that its Text property contains a value.
        if (block.Type == "text" &&
            !string.IsNullOrWhiteSpace(block.Text))
        {
          // Add the text from this block to our list.
          textParts.Add(block.Text);
        }
      }

      // Combine all collected text blocks into one string.
      // "\n" inserts a new line between multiple text blocks.
      // Trim removes unnecessary whitespace at the beginning
      // and end of the generated summary.
      string summary = string.Join("\n", textParts).Trim();

      // Verify that Claude returned a non-empty summary.
      if (string.IsNullOrWhiteSpace(summary))
      {
        // Stop processing if no useful text was generated.
        throw new AIException("Claude returned an empty summary.");
      }

      // STEP 10: Read the model information and token usage.

      // Read the model identifier returned in Claude's JSON response.
      // This identifies the model reported by the inference service.
      string? modelName = claudeResponse.Model;

      // Read why Claude stopped generating its response.
      // For example, end_turn means Claude finished its turn.
      // max_tokens means generation stopped at the output-token limit.
      string? stopReason = claudeResponse.StopReason;

      // Read the number of input tokens reported by Claude.
      // Usage? safely handles cases where Usage is null.
      // ?? 0 returns zero if token usage is unavailable.
      int inputTokens = claudeResponse.Usage?.InputTokens ?? 0;

      // Read the number of output tokens generated by Claude.
      // Return zero if the usage information is missing.
      int outputTokens = claudeResponse.Usage?.OutputTokens ?? 0;

      // STEP 11: Return the result to our ASP.NET Core controller.

      // Create a response DTO containing only the details
      // our Customer Support Web API needs to return.
      return new FoundryClaudeDemoResponseDTO
      {
        // Name of the Claude deployment that we requested.
        DeploymentName = deployment,

        // Model identifier returned by Claude.
        ModelName = modelName,

        // Generated customer support ticket summary.
        Summary = summary,

        // Reason the model stopped generating.
        StopReason = stopReason,

        // Number of input tokens consumed.
        InputTokens = inputTokens,

        // Number of output tokens generated.
        OutputTokens = outputTokens
      };
    }
  }
}

