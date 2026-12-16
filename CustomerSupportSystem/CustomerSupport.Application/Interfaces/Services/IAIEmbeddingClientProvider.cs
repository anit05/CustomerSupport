using Microsoft.Extensions.AI;
namespace CustomerSupport.Application.Interfaces.Services
{
  public interface IAIEmbeddingClientProvider
  {
    // Returns the name of the currently configured Embedding provider.
    // For example: OpenAI, Ollama, or Foundry.
    string ProviderName { get; }

    // Returns the Embedding Generator for the configured provider.
    // The first generic parameter (string) represents the input text type.
    // The second generic parameter (Embedding<float>) represents
    // the generated Embedding containing floating-point values.
    // This common interface allows us to generate Embeddings
    // without depending on any provider-specific SDK.
    IEmbeddingGenerator<string, Embedding<float>> GetClient();
  }
}