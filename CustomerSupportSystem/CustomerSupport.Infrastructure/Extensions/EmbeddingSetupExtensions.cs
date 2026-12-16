using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Infrastructure.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OpenAI;
using OpenAI.Embeddings;
using System.ClientModel;

namespace CustomerSupport.Infrastructure.Extensions
{
  public static class EmbeddingSetupExtensions
  {
    // Extension method to configure Embedding settings and register
    // different Embedding providers in the DI container.
    public static IServiceCollection AddEmbeddingSetup(
        this IServiceCollection services,
        IConfiguration configuration)
    {
      // Bind the Embeddings section from appsettings.json
      // to the EmbeddingSettings class and validate its values.
      services.AddOptions<EmbeddingSettings>()
          .Bind(configuration.GetSection(EmbeddingSettings.SectionName))

          // Ensure that the configured provider is supported.
          .Validate(s => s.Provider is "OpenAI" or "Ollama" or "Foundry",
                  "Invalid provider.")

          // Ensure that the configured timeout is between 10 and 300 seconds.
          .Validate(
              s => s.TimeoutSeconds is >= 10 and <= 300,
              "Embedding timeout must be between 10 and 300 seconds.")

          // Ensure that a model name or deployment name
          // is configured for the selected Embedding provider.
          .Validate(s => !string.IsNullOrWhiteSpace(s.GetModelName()),
              "Embedding model or deployment is required.")

          // Validate these settings when the application starts.
          // If validation fails, the application fails to start.
          .ValidateOnStart();

      // Register the OpenAI Embedding Generator with the key "OpenAI".
      // Singleton means the same generator instance will be reused
      // throughout the application lifetime once it is created.
      services.AddKeyedSingleton<
          IEmbeddingGenerator<string, Embedding<float>>>(
          "OpenAI", (provider, key) =>
          {
            // Retrieve the configured Embedding settings from DI.
            EmbeddingSettings settings = GetSettings(provider);

            // Create the OpenAI Embedding Client using the
            // configured model name and OpenAI API key.
            EmbeddingClient client = new EmbeddingClient(
                      settings.OpenAIModel,
                      Required(configuration, "OpenAI:ApiKey"));

            // Convert the OpenAI-specific client into an implementation
            // of the common IEmbeddingGenerator interface.
            return client.AsIEmbeddingGenerator();
          });

      // Register the Ollama Embedding Generator with the key "Ollama".
      services.AddKeyedSingleton<
          IEmbeddingGenerator<string, Embedding<float>>>(
          "Ollama", (provider, key) =>
          {
            // Retrieve the configured Embedding settings from DI.
            EmbeddingSettings settings = GetSettings(provider);

            // Read the Ollama server URL from configuration.
            // If it is not configured, use the default local URL.
            string endpoint = configuration["Ollama:BaseUrl"]
                      ?? "http://localhost:11434/";

            // Create an OllamaApiClient using the server URL
            // and the configured Embedding Model name.
            // OllamaApiClient directly implements IEmbeddingGenerator,
            // so no additional adapter method is required.
            return new OllamaApiClient(
                      new Uri(endpoint), settings.OllamaModel);
          });

      // Register the Microsoft Foundry Embedding Generator
      // with the key "Foundry".
      services.AddKeyedSingleton<
          IEmbeddingGenerator<string, Embedding<float>>>(
          "Foundry", (provider, key) =>
          {
            // Retrieve the configured Embedding settings from DI.
            EmbeddingSettings settings = GetSettings(provider);

            // Read the Microsoft Foundry OpenAI-compatible
            // inference base URL from configuration.
            string endpoint = Required(configuration,
                      "FoundryEmbeddings:Endpoint");

            // Read the Microsoft Foundry API key used for authentication.
            string apiKey = Required(configuration,
                      "FoundryEmbeddings:ApiKey");

            // Configure the OpenAI SDK to send requests to
            // Microsoft Foundry instead of the default OpenAI endpoint.
            OpenAIClientOptions options = new OpenAIClientOptions
            {
              Endpoint = new Uri(endpoint)
            };

            // Create the Embedding Client using the Foundry
            // deployment name, API key, and endpoint configuration.
            EmbeddingClient client = new EmbeddingClient(
                      settings.FoundryDeployment,
                      new ApiKeyCredential(apiKey), options);

            // Adapt the Foundry-backed Embedding Client
            // to the common IEmbeddingGenerator interface.
            return client.AsIEmbeddingGenerator();
          });

      // Register AIEmbeddingClientProvider as the implementation
      // of the IAIEmbeddingClientProvider interface.
      services.AddScoped<IAIEmbeddingClientProvider, AIEmbeddingClientProvider>();

      // Return the service collection to support method chaining
      // and allow additional services to be registered.
      return services;
    }

    // Helper method to retrieve the configured and validated
    // EmbeddingSettings object from the DI container.
    private static EmbeddingSettings GetSettings(IServiceProvider provider)
    {
      // GetRequiredService retrieves the registered IOptions object.
      // The Value property returns the actual EmbeddingSettings object.
      return provider.GetRequiredService<IOptions<EmbeddingSettings>>().Value;
    }

    // Helper method to retrieve a mandatory configuration value,
    // such as an API key or service endpoint.
    private static string Required(IConfiguration configuration, string key)
    {
      // Retrieve the configuration value using the supplied key.
      string? value = configuration[key];

      // Throw an exception if the required configuration value
      // is missing, empty, or contains only whitespace.
      if (string.IsNullOrWhiteSpace(value))
      {
        throw new InvalidOperationException($"Configuration '{key}' is missing.");
      }

      // Return the valid configuration value.
      return value;
    }
  }
}
