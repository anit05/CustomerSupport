using CustomerSupport.Application.Exceptions;
using System.Text.Json;

namespace CustomerSupport.API.Azure
{
  public sealed class AzureOpenAIDemoService
  {
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureOpenAIDemoService> _logger;

    public AzureOpenAIDemoService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<AzureOpenAIDemoService> logger)
    {
      _httpClient = httpClient;
      _configuration = configuration;
      _logger = logger;
    }

    public async Task<AzureOpenAIDemoResponseDTO> SummarizeAsync(string ticketText)
    {
      // Step 1: Read Azure OpenAI settings from configuration.
      // The API key comes from User Secrets during development.
      string endpoint = _configuration["AzureOpenAI:Endpoint"]
          ?? throw new InvalidOperationException(
              "AzureOpenAI:Endpoint is missing.");

      string deployment = _configuration["AzureOpenAI:Deployment"]
          ?? throw new InvalidOperationException(
              "AzureOpenAI:Deployment is missing.");

      string apiKey = _configuration["AzureOpenAI:ApiKey"]
          ?? throw new InvalidOperationException(
              "AzureOpenAI:ApiKey is missing.");

      // Step 2: Prepare the Azure OpenAI Chat Completions URL.
      // We use the v1 REST API directly without an AI SDK.
      string requestUrl = endpoint.TrimEnd('/')
          + "/openai/v1/chat/completions";

      // Step 3: Prepare the request body.
      // model: The Azure deployment name we want to call.
      // system: Instructions that guide the AI model.
      // user: The customer ticket to summarize.
      // max_tokens: Maximum tokens allowed in the response.
      var requestBody = new
      {
        model = deployment,
        messages = new[]
          {
                    new
                    {
                        role = "system",
                        content = "Summarize the customer ticket in 2-3 sentences. " +
                                  "Use only the facts provided. " +
                                  "Do not invent a resolution."
                    },
                    new
                    {
                        role = "user",
                        content = ticketText
                    }
                },
        max_tokens = 250
      };

      // Step 4: Create an HTTP POST request.
      // Include the API key for authentication.
      // Convert the request body into JSON automatically.
      using var request = new HttpRequestMessage(
          HttpMethod.Post,
          requestUrl);

      request.Headers.Add("api-key", apiKey);

      request.Content = JsonContent.Create(requestBody);

      // Step 5: Send the request to Azure OpenAI.
      using HttpResponseMessage response =
          await _httpClient.SendAsync(request);

      // Step 6: Check whether Azure processed the request.
      if (!response.IsSuccessStatusCode)
      {
        _logger.LogWarning(
            "Azure OpenAI HTTP demo failed with status {StatusCode}.",
            (int)response.StatusCode);

        throw new AIException("Azure OpenAI could not summarize the ticket.");
      }

      // Step 7: Read the JSON response returned by Azure OpenAI.
      // Read the HTTP response body as a stream.
      // A stream allows us to read the response data
      // without first converting it into a string.
      await using var responseStream =
          await response.Content.ReadAsStreamAsync();

      // Parse the JSON data from the response stream into a JsonDocument.
      // JsonDocument allows us to access individual JSON properties.
      using JsonDocument document =
          await JsonDocument.ParseAsync(responseStream);

      // Get the root element of the JSON document.
      // The root element represents the complete JSON response and allows us
      // to access properties such as "model", "choices", and "usage".
      JsonElement root = document.RootElement;

      // Step 8: Read the model identifier returned by Azure OpenAI.
      // Declare a nullable string variable to store the model name.
      // Initially, set it to null because we have not read the model name yet.
      string? modelName = null;

      // Check whether the root JSON object contains a property named "model".
      // If the property exists, store its value in the modelElement variable.
      if (root.TryGetProperty("model", out JsonElement modelElement))
      {
        // Check whether the "model" property's value is a JSON string.
        // This prevents us from trying to read a non-string value as a string.
        if (modelElement.ValueKind == JsonValueKind.String)
        {
          // Extract the string value from the "model" property.
          // For example, Azure may return "gpt-4o-2024-11-20".
          // Store the extracted value in the modelName variable.
          modelName = modelElement.GetString();
        }
      }

      // Step 9: Extract the generated summary from the Azure OpenAI response.
      // Get the "choices" property from the root JSON object.
      // The "choices" property contains an array of AI-generated responses.
      string? summary = root.GetProperty("choices")[0]

          // Select the first response from the "choices" array using index [0].
          // Get its "message" property, which contains the AI's response message.
          .GetProperty("message")

          // Get the "content" property from the message.
          // The "content" property contains the actual AI-generated summary.
          .GetProperty("content")

          // Convert the "content" value from JSON into a C# string.
          // Store the extracted summary in the summary variable.
          .GetString();

      // Ensure Azure returned a valid summary.
      if (string.IsNullOrWhiteSpace(summary))
      {
        throw new AIException("Azure OpenAI returned an empty summary.");
      }

      // Step 10: Read input and output token usage.
      // Declare an integer variable to store the number of input tokens.
      // Initially, set it to 0 because we have not read the token usage yet.
      int inputTokens = 0;

      // Declare an integer variable to store the number of output tokens.
      // Initially, set it to 0 because we have not read the token usage yet.
      int outputTokens = 0;

      // Check whether the root JSON object contains a property named "usage".
      // If the property exists, store its value in the usage variable.
      // The "usage" property contains token consumption details.
      if (root.TryGetProperty("usage", out JsonElement usage))
      {
        // Check whether the "usage" object contains a property named "prompt_tokens".
        // If it exists, store its value in the promptTokens variable.
        if (usage.TryGetProperty(
            "prompt_tokens", out JsonElement promptTokens))
        {
          // Convert the "prompt_tokens" value into an integer.
          // Store the number of input tokens in the inputTokens variable.
          inputTokens = promptTokens.GetInt32();
        }

        // Check whether the "usage" object contains a property named "completion_tokens".
        // If it exists, store its value in the completionTokens variable.
        if (usage.TryGetProperty(
            "completion_tokens", out JsonElement completionTokens))
        {
          // Convert the "completion_tokens" value into an integer.
          // Store the number of generated output tokens in the outputTokens variable.
          outputTokens = completionTokens.GetInt32();
        }
      }

      // Step 11: Return the deployment, model identifier,
      // generated summary, and token usage to the API.
      return new AzureOpenAIDemoResponseDTO
      {
        DeploymentName = deployment,
        ModelName = modelName,
        Summary = summary,
        InputTokens = inputTokens,
        OutputTokens = outputTokens
      };
    }
  }
}
