using CommunityToolkit.VectorData.Qdrant;
using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.VectorData;
using Qdrant.Client;

namespace CustomerSupport.Infrastructure.Extensions
{
  public static class VectorStoreSetupExtensions
  {
    // Extension method responsible for configuring and registering
    // the selected Vector Store and its corresponding Repository
    // in the Dependency Injection container.
    // This method is called from Program.cs during application startup.
    public static IServiceCollection AddVectorStoreSetup(
        this IServiceCollection services,
        IConfiguration configuration)
    {
      // Read the VectorStore configuration section from appsettings.json
      // and map its values to the VectorStoreSettings class.
      // Other classes can access these settings using IOptions<VectorStoreSettings>.
      services.AddOptions<VectorStoreSettings>()
          .Bind(configuration.GetRequiredSection(VectorStoreSettings.SectionName))

          // Validate the common Vector Store settings.
          // All the following conditions must be satisfied.
          .Validate(s =>

              // Ensure that the Vector Database provider is specified.
              !string.IsNullOrWhiteSpace(s.Provider) &&

              // Ensure that the Collection name is specified.
              !string.IsNullOrWhiteSpace(s.CollectionName) &&

              // Ensure that the Embedding provider and model are specified.
              !string.IsNullOrWhiteSpace(s.EmbeddingProvider) &&
              !string.IsNullOrWhiteSpace(s.EmbeddingModel) &&

              // Ensure that the Embedding dimensions and maximum
              // number of search results are greater than zero.
              s.Dimensions > 0 &&
              s.MaximumResults > 0 &&

              // Ensure that the minimum similarity score is a valid
              // numerical value, not NaN or positive/negative Infinity.
              double.IsFinite(s.MinimumSimilarityScore) &&

              // Cosine Similarity scores range from -1.0 to +1.0.
              // Ensure that the configured score falls within this range.
              s.MinimumSimilarityScore >= -1.0 &&
              s.MinimumSimilarityScore <= 1.0,

              "Invalid VectorStore settings.")

          // Perform configuration validation during application startup.
          // If any validation fails, the application will fail to start,
          // allowing us to identify configuration errors early.
          .ValidateOnStart();

      // Retrieve the configured Vector Database provider.
      // This determines which Vector Database implementation
      // will be registered in the Dependency Injection container.
      string provider = configuration["VectorStore:Provider"] ?? string.Empty;

      // Register the appropriate Vector Store and Repository
      // based on the configured provider.
      // Currently, our application supports only Qdrant.
      // Additional providers can be supported in the future.
      switch (provider)
      {
        case "Qdrant":
          // Retrieve the hostname or IP address of the Qdrant server.
          // If not configured, use 127.0.0.1 (the local computer).
          string host = configuration["VectorStore:Qdrant:Host"] ?? "127.0.0.1";

          // Retrieve the gRPC port used by the Qdrant .NET Client.
          // Qdrant uses port 6333 for HTTP REST API communication
          // and port 6334 for gRPC communication by default.
          int port = configuration.GetValue<int>("VectorStore:Qdrant:Port", 6334);

          // Validate the Qdrant connection settings.
          // The host must not be empty, and the port must
          // be within the valid range of 1 to 65535.
          if (string.IsNullOrWhiteSpace(host) || port < 1 || port > 65535)
          {
            throw new InvalidOperationException("Invalid Qdrant host or port.");
          }

          // Register the common VectorStore abstraction provided
          // by Microsoft.Extensions.VectorData using the
          // Qdrant-specific Vector Store implementation.
          services.AddSingleton<VectorStore>(_ =>
          {
            // Create the Qdrant .NET Client using the configured
            // hostname and gRPC port.
            // This client handles the actual network communication
            // between our .NET application and the Qdrant server.
            QdrantClient client = new QdrantClient(host: host, port: port);

            // Create the Qdrant Vector Store Connector provided
            // by the CommunityToolkit.VectorData.Qdrant package.
            //
            // This connector translates common Vector Store
            // operations, such as Collection creation, Upsert,
            // and Vector Search, into Qdrant-specific requests
            // using the underlying QdrantClient.
            //
            // ownsClient: true means that the Vector Store
            // is responsible for disposing the QdrantClient
            // when the Vector Store itself is disposed.
            return new QdrantVectorStore(client, ownsClient: true);
          });

          // Register the Application Layer Repository interface
          // with its Qdrant-specific Infrastructure implementation.
          //
          // Whenever the Application Service requests an
          // ISupportKnowledgeVectorRepository, Dependency Injection
          // provides a QdrantSupportKnowledgeVectorRepository.
          services.AddScoped<ISupportKnowledgeVectorRepository, QdrantSupportKnowledgeVectorRepository>();

          break;

        default:
          // Reject unsupported Vector Database providers.
          // This prevents the application from starting with
          // a provider that has not yet been implemented.
          throw new InvalidOperationException($"Unsupported Vector Store provider: {provider}.");
      }

      // Return the IServiceCollection to support method chaining
      // and further service registrations in Program.cs.
      return services;
    }
  }
}

