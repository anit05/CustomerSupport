using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CustomerSupport.Infrastructure.Services
{
  public sealed class AIEmbeddingClientProvider : IAIEmbeddingClientProvider
  {
    // Used to retrieve the registered Embedding Generators
    // from the Dependency Injection container.
    private readonly IServiceProvider _services;

    // Stores the Embedding configuration settings
    // loaded from the Embeddings section of appsettings.json.
    private readonly EmbeddingSettings _settings;

    // Constructor injection to receive the required dependencies
    // from the Dependency Injection container.
    public AIEmbeddingClientProvider(
        IServiceProvider services,
        IOptions<EmbeddingSettings> settings)
    {
      // Store the service provider for retrieving registered generators.
      _services = services;

      // The Value property returns the actual EmbeddingSettings object
      // containing the configured provider, models, and timeout.
      _settings = settings.Value;
    }

    // Returns the name of the currently configured Embedding provider.
    // For example: OpenAI, Ollama, or Foundry.
    public string ProviderName => _settings.Provider;

    // Returns the Embedding Generator associated with
    // the currently configured Embedding provider.
    public IEmbeddingGenerator<string, Embedding<float>> GetClient()
    {
      // Retrieve the registered Embedding Generator from the DI container
      // using the configured provider name as the service key.
      // For example, if ProviderName is "Ollama", it returns
      // the Embedding Generator registered with the "Ollama" key.
      // If no matching service is registered, it throws an exception.
      return _services.GetRequiredKeyedService<
          IEmbeddingGenerator<string, Embedding<float>>>(
              ProviderName);
    }
  }
}

