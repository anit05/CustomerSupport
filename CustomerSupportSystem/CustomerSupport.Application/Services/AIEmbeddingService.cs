using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CustomerSupport.Application.Services
{
  public sealed class AIEmbeddingService : IAIEmbeddingService
  {
    // Used to retrieve the currently configured Embedding Generator.
    private readonly IAIEmbeddingClientProvider _provider;

    // Stores the Embedding configuration settings, such as
    // provider name, model name, and operation timeout.
    private readonly EmbeddingSettings _settings;

    // Used to log errors that occur during Embedding Generation.
    private readonly ILogger<AIEmbeddingService> _logger;

    // Receive the required dependencies through constructor injection.
    public AIEmbeddingService(
        IAIEmbeddingClientProvider provider,
        IOptions<EmbeddingSettings> settings,
        ILogger<AIEmbeddingService> logger)
    {
      _provider = provider;

      // Retrieve the actual configuration object from IOptions.
      _settings = settings.Value;

      _logger = logger;
    }

    // Generates an Embedding for a single text input.
    public async Task<EmbeddingResponseDTO> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
      // Convert the single text into an array containing one item.
      // Reuse the GenerateBatchAsync() method to avoid duplicating
      // the validation and Embedding Generation logic.
      IReadOnlyList<EmbeddingResponseDTO> results =
          await GenerateBatchAsync(new[] { text }, cancellationToken);

      // Since we supplied only one text, return the first result.
      return results[0];
    }

    // Generates a separate Embedding for each text in the collection.
    public async Task<IReadOnlyList<EmbeddingResponseDTO>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
      // Ensure that the input collection is not null or empty
      // and contains a maximum of 20 text inputs.
      if (texts is null || texts.Count == 0 || texts.Count > 20)
      {
        throw new ApplicationValidationException(
            new[] { "Provide between 1 and 20 text inputs." });
      }

      // Validate each individual text before sending it to the AI provider.
      foreach (string text in texts)
      {
        // Reject null, empty, whitespace-only texts,
        // and texts containing more than 4000 characters.
        if (string.IsNullOrWhiteSpace(text) || text.Length > 4000)
        {
          throw new ApplicationValidationException(
              new[] { "Each text must be non-blank " +
                            "and contain at most 4000 characters." });
        }
      }

      // Create a linked CancellationTokenSource that allows the
      // operation to be cancelled either by the caller or by a timeout.
      using CancellationTokenSource timeoutSource =
          CancellationTokenSource.CreateLinkedTokenSource(
              cancellationToken);

      // Request cancellation if the Embedding Generation operation
      // exceeds the timeout configured in appsettings.json.
      timeoutSource.CancelAfter(
          TimeSpan.FromSeconds(_settings.TimeoutSeconds));

      try
      {
        // Retrieve the Embedding Generator for the configured provider.
        // It can be OpenAI, Ollama, or Microsoft Foundry.
        // All providers are accessed through the same generic interface.
        IEmbeddingGenerator<string, Embedding<float>> generator =
            _provider.GetClient();

        // Send the collection of texts to the selected Embedding Model.
        // The model generates a separate Embedding for each input text.
        // Pass the linked cancellation token to support both
        // caller cancellation and the configured operation timeout.
        GeneratedEmbeddings<Embedding<float>> embeddings =
            await generator.GenerateAsync(
                texts, cancellationToken: timeoutSource.Token);

        // Ensure that the number of generated Embeddings
        // matches the number of input texts.
        // For example, five input texts must produce five Embeddings.
        if (embeddings.Count != texts.Count)
        {
          throw new AIException("Unexpected result count.");
        }

        // Create a list to store the Embedding Response DTOs.
        List<EmbeddingResponseDTO> results = new();

        // Retrieve the number of dimensions from the first Embedding.
        // All Embeddings in the same batch should have this dimension count.
        int dimensions = embeddings[0].Vector.Length;

        // Iterate through each generated Embedding.
        for (int i = 0; i < embeddings.Count; i++)
        {
          // Convert the generated Embedding into a floating-point array.
          float[] vector = embeddings[i].Vector.ToArray();

          // Validate the generated Embedding vector to ensure that:
          // 1. The vector is not empty.
          // 2. The vector has the same number of dimensions as the first Embedding.
          // 3. The vector does not contain invalid numerical values, such as:
          //    - NaN (Not a Number): Represents an undefined mathematical result,
          //      such as dividing zero by zero (0.0f / 0.0f).
          //    - Positive Infinity: Represents a positive infinite value,
          //      such as dividing a positive number by zero (1.0f / 0.0f).
          //    - Negative Infinity: Represents a negative infinite value,
          //      such as dividing a negative number by zero (-1.0f / 0.0f).
          //
          // The float.IsFinite() method returns true if the value is neither
          // NaN nor positive or negative Infinity.
          if (vector.Length == 0 ||
              vector.Length != dimensions ||
              vector.Any(value => !float.IsFinite(value)))
          {
            throw new AIException("Invalid Embedding vector.");
          }

          // Create a Response DTO containing the generated Embedding
          // and the information associated with its original input text.
          results.Add(new EmbeddingResponseDTO
          {
            // Position of the original text in the input collection.
            Index = i,

            // Original text for which the Embedding was generated.
            Text = texts[i],

            // Name of the selected Embedding provider.
            Provider = _provider.ProviderName,

            // Configured Embedding Model or deployment name.
            Model = _settings.GetModelName(),

            // Total number of numerical values in the vector.
            Dimensions = vector.Length,

            // Actual numerical representation of the input text.
            Vector = vector
          });
        }

        // Return the generated Embeddings along with their
        // corresponding input texts and model information.
        return results;
      }
      catch (OperationCanceledException)
          when (cancellationToken.IsCancellationRequested)
      {
        // The caller has requested cancellation.
        // Re-throw the original exception without treating it
        // as an AI provider failure.
        throw;
      }
      catch (OperationCanceledException)
          when (timeoutSource.IsCancellationRequested)
      {
        // The operation has exceeded the configured timeout.
        // Throw a custom AIException so that our Global Exception
        // Handler can return an appropriate error response.
        throw new AIException("Embedding operation timed out.");
      }
      catch (AIException)
      {
        // If an AIException has already been thrown,
        // re-throw it to preserve the original error information.
        throw;
      }
      catch (Exception ex)
      {
        // Log unexpected errors along with the provider name
        // and exception type for troubleshooting.
        // Avoid logging sensitive input texts or API credentials.
        _logger.LogWarning(
            "Embedding failed. Provider: {Provider}, Type: {Type}",
            _provider.ProviderName, ex.GetType().Name);

        // Throw a generic AIException instead of exposing
        // internal provider-specific error details to the client.
        throw new AIException("Unable to generate Embeddings.");
      }
    }
  }
}
