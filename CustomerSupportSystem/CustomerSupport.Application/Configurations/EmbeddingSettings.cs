namespace CustomerSupport.Application.Configurations
{
  public sealed class EmbeddingSettings
  {
    // Specifies the configuration section name in appsettings.json
    // from which the Embedding settings will be loaded.
    public const string SectionName = "Embeddings";

    // Specifies which provider will be used to generate Embeddings.
    // Supported providers: OpenAI, Ollama, and Foundry.
    // Default is OpenAI
    public string Provider { get; set; } = "OpenAI";

    // Specifies the Embedding Model to use
    // when OpenAI is selected.
    public string OpenAIModel { get; set; } = "text-embedding-3-small";

    // Specifies the locally downloaded Embedding Model
    // to use when Ollama is selected.
    public string OllamaModel { get; set; } = "nomic-embed-text";

    // Specifies the Embedding Model deployment name
    // created in the Microsoft Foundry portal.
    public string FoundryDeployment { get; set; } = string.Empty;

    // Specifies the maximum time, in seconds, allowed
    // for an Embedding Generation operation to complete.
    public int TimeoutSeconds { get; set; } = 120;

    // Returns the model name or deployment name
    // based on the currently selected Embedding provider.
    public string GetModelName()
    {
      return Provider switch
      {
        // Return the configured OpenAI Embedding Model name.
        "OpenAI" => OpenAIModel,

        // Return the configured Ollama Embedding Model name.
        "Ollama" => OllamaModel,

        // Return the configured Microsoft Foundry deployment name.
        "Foundry" => FoundryDeployment,

        // Return an empty string if the provider is not supported.
        _ => string.Empty
      };
    }
  }
}
