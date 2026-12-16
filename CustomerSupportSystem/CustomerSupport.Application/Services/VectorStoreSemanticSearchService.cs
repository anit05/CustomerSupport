using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.DTOs.FAQs;
using CustomerSupport.Application.DTOs.KnowledgeBase;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Helpers;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Application.Models;
using CustomerSupport.Domain.Entities;
using Microsoft.Extensions.Options;

namespace CustomerSupport.Application.Services
{
  public sealed class VectorStoreSemanticSearchService : ISemanticSearchService
  {
    // Used to retrieve Knowledge Base Articles from SQL Server.
    private readonly IKnowledgeBaseRepository _knowledgeBaseRepository;

    // Used to retrieve FAQs from SQL Server.
    private readonly IFAQRepository _faqRepository;

    // Used to generate Embeddings for stored content
    // and customer search queries.
    private readonly IAIEmbeddingService _embeddingService;

    // Used to store and search Vector Records.
    private readonly ISupportKnowledgeVectorRepository _vectorRepository;

    // Contains the Vector Store configuration settings.
    private readonly VectorStoreSettings _settings;

    // Our existing Embedding Service supports
    // a maximum of 20 text inputs per batch.
    private const int BatchSize = 20;

    // Maximum supported text length per Embedding input.
    private const int MaximumTextLength = 4000;

    // Names of our original SQL Server tables.
    private const string FAQSourceTable = "FAQs";

    private const string KnowledgeBaseSourceTable = "KnowledgeBaseArticles";

    // Our existing source entities do not contain
    // a business category property.
    // Therefore, use General as the default category.
    private const string DefaultCategory = "General";

    public VectorStoreSemanticSearchService(
        IKnowledgeBaseRepository knowledgeBaseRepository,
        IFAQRepository faqRepository,
        IAIEmbeddingService embeddingService,
        ISupportKnowledgeVectorRepository vectorRepository,
        IOptions<VectorStoreSettings> options)
    {
      _knowledgeBaseRepository = knowledgeBaseRepository;
      _faqRepository = faqRepository;
      _embeddingService = embeddingService;
      _vectorRepository = vectorRepository;
      _settings = options.Value;
    }

    // Builds or updates the Vector Search index using
    // FAQs and Knowledge Base Articles from SQL Server.
    public async Task<int> BuildIndexAsync(CancellationToken cancellationToken = default)
    {
      // Ensure that the Collection exists even when
      // there are no FAQs or Knowledge Base Articles.
      await _vectorRepository.UpsertAsync(Array.Empty<SupportKnowledgeEmbedding>(), cancellationToken);

      // Generate and store Knowledge Base Article Embeddings.
      int knowledgeBaseCount = await IndexKnowledgeBaseArticlesAsync(cancellationToken);

      // Generate and store FAQ Embeddings.
      int faqCount = await IndexFAQsAsync(cancellationToken);

      // Return the total number of processed records.
      return knowledgeBaseCount + faqCount;
    }

    // Retrieves and indexes active, published
    // Knowledge Base Articles from SQL Server.
    private async Task<int> IndexKnowledgeBaseArticlesAsync(CancellationToken cancellationToken)
    {
      // Maintain the total number of processed Articles.
      int totalRecords = 0;

      // Start retrieving records from the first page.
      int pageNumber = 1;

      while (true)
      {
        // Stop processing if cancellation is requested.
        cancellationToken.ThrowIfCancellationRequested();

        // Retrieve up to 20 Articles at a time.
        KnowledgeBaseQueryParameters parameters = new()
        {
          PageNumber = pageNumber,
          PageSize = BatchSize
        };

        // includeAll: false retrieves only
        // active and published Knowledge Base Articles.
        PagedResult<KnowledgeBaseArticle> page =
            await _knowledgeBaseRepository.SearchAsync(parameters, includeAll: false);

        // Stop if there are no more Articles.
        if (page.Items.Count == 0)
        {
          break;
        }

        // Create Application models for the current batch.
        List<SupportKnowledgeEmbedding> records = new();

        foreach (KnowledgeBaseArticle article in page.Items)
        {
          SupportKnowledgeEmbedding record = new()
          {
            // Generate a consistent GUID using
            // the original table name and Article ID.
            Id = VectorRecordIdHelper.GenerateId(KnowledgeBaseSourceTable, article.Id),

            // Preserve the original SQL Server primary key.
            SourceId = article.Id,

            // Identify the original database table.
            SourceTable = KnowledgeBaseSourceTable,

            // Use the associated Product Name as the Category.
            // If no product is associated with the Knowledge Base Article,
            // use General as the default Category.
            Category = article.Product?.Name ?? DefaultCategory,

            // Preserve the original Article Title.
            Title = article.Title,

            // Preserve the original Article Content.
            Content = article.Content
          };

          records.Add(record);
        }

        // Generate Embeddings and save the current batch.
        totalRecords += await GenerateAndSaveBatchAsync(records, cancellationToken);

        // Stop when all pages have been processed.
        if (!page.HasNextPage)
        {
          break;
        }

        // Move to the next page.
        pageNumber++;
      }

      return totalRecords;
    }

    // Retrieves and indexes active FAQs from SQL Server.
    private async Task<int> IndexFAQsAsync(CancellationToken cancellationToken)
    {
      // Maintain the total number of processed FAQs.
      int totalRecords = 0;

      // Start retrieving records from the first page.
      int pageNumber = 1;

      while (true)
      {
        // Stop processing if cancellation is requested.
        cancellationToken.ThrowIfCancellationRequested();

        // Retrieve up to 20 FAQs at a time.
        FAQQueryParameters parameters = new()
        {
          PageNumber = pageNumber,
          PageSize = BatchSize
        };

        // includeInactive: false retrieves only active FAQs.
        PagedResult<FAQ> page =
            await _faqRepository.SearchAsync(parameters, includeInactive: false);

        // Stop if there are no more FAQs.
        if (page.Items.Count == 0)
        {
          break;
        }

        // Create Application models for the current batch.
        List<SupportKnowledgeEmbedding> records = new();

        foreach (FAQ faq in page.Items)
        {
          SupportKnowledgeEmbedding record = new()
          {
            // Generate a consistent GUID using
            // the original table name and FAQ ID.
            Id = VectorRecordIdHelper.GenerateId(FAQSourceTable, faq.Id),

            // Preserve the original SQL Server primary key.
            SourceId = faq.Id,

            // Identify the original database table.
            SourceTable = FAQSourceTable,

            // Use the associated Product Name as the Category.
            // If no product is associated with the FAQ,
            // use General as the default Category.
            Category = faq.Product?.Name ?? DefaultCategory,

            // Map the FAQ Question to Title.
            Title = faq.Question,

            // Map the FAQ Answer to Content.
            Content = faq.Answer
          };

          records.Add(record);
        }

        // Generate Embeddings and save the current batch.
        totalRecords += await GenerateAndSaveBatchAsync(records, cancellationToken);

        // Stop when all pages have been processed.
        if (!page.HasNextPage)
        {
          break;
        }

        // Move to the next page.
        pageNumber++;
      }

      return totalRecords;
    }

    // Combines Title and Content to prepare the text
    // that will be sent to the Embedding Model.
    private static string PrepareEmbeddingText(string title, string content)
    {
      // Include both Title and Content so that
      // both contribute to the generated Embedding.
      string text = $"{title}\n\n{content}".Trim();

      // Reject empty Embedding inputs.
      if (string.IsNullOrWhiteSpace(text))
      {
        throw new ApplicationValidationException(new[]
        {
                    "The source record contains no searchable text."
                });
      }

      // Our existing Embedding Service accepts
      // a maximum of 4000 characters per input.
      if (text.Length > MaximumTextLength)
      {
        text = text[..MaximumTextLength];
      }

      // Return the prepared text for Embedding Generation.
      return text;
    }

    // Generates Embeddings for a batch of records
    // and stores the validated records in Qdrant.
    private async Task<int> GenerateAndSaveBatchAsync(
        IReadOnlyList<SupportKnowledgeEmbedding> records,
        CancellationToken cancellationToken)
    {
      // Avoid generating Embeddings for an empty batch.
      if (records.Count == 0)
      {
        return 0;
      }

      // Prepare the text directly from Title and Content.
      // FAQ: Question + Answer.
      // Knowledge Base Article: Title + Content.
      string[] texts = records
          .Select(record => PrepareEmbeddingText(record.Title, record.Content))
          .ToArray();

      // Generate Embeddings for the entire batch.
      IReadOnlyList<EmbeddingResponseDTO> embeddings =
          await _embeddingService.GenerateBatchAsync(texts, cancellationToken);

      // Ensure that exactly one Embedding was returned for every input record.
      if (embeddings.Count != records.Count)
      {
        throw new AIException("Unexpected Embedding count.");
      }

      // Assign each generated Embedding to its corresponding Application model.
      for (int i = 0; i < records.Count; i++)
      {
        // Retrieve the corresponding Embedding response.
        EmbeddingResponseDTO item = embeddings[i];

        // Validate the provider, model, dimensions, and numerical values.
        ValidateEmbedding(item);

        // Assign the generated numerical vector.
        records[i].Embedding = item.Vector;
      }

      // Store the entire validated batch in Qdrant.
      // Existing records are updated using consistent GUIDs.
      await _vectorRepository.UpsertAsync(records, cancellationToken);

      // Return the number of successfully processed records.
      return records.Count;
    }

    // Performs Semantic Search using the customer's query
    // and optional Metadata Filters.
    public async Task<IReadOnlyList<SemanticSearchResultDTO>> SearchAsync(
            SemanticSearchRequestDTO semanticSearchRequestDTO,
            CancellationToken cancellationToken = default)
    {
      // Validate the search query.
      if (string.IsNullOrWhiteSpace(semanticSearchRequestDTO.Query) ||
          semanticSearchRequestDTO.Query.Length > MaximumTextLength)
      {
        throw new ApplicationValidationException(new[]
        {
                    "Provide a valid search query of up to 4000 characters."
                });
      }

      // Remove unnecessary spaces from the query.
      semanticSearchRequestDTO.Query = semanticSearchRequestDTO.Query.Trim();

      // Normalize the optional Metadata Filters.
      semanticSearchRequestDTO.SourceTable =
          string.IsNullOrWhiteSpace(semanticSearchRequestDTO.SourceTable)
          ? null
          : semanticSearchRequestDTO.SourceTable.Trim();

      semanticSearchRequestDTO.Category =
          string.IsNullOrWhiteSpace(semanticSearchRequestDTO.Category)
          ? null
          : semanticSearchRequestDTO.Category.Trim();

      // Validate and normalize the original table name.
      if (semanticSearchRequestDTO.SourceTable is not null)
      {
        if (semanticSearchRequestDTO.SourceTable.Equals(
            FAQSourceTable, StringComparison.OrdinalIgnoreCase))
        {
          semanticSearchRequestDTO.SourceTable = FAQSourceTable;
        }
        else if (semanticSearchRequestDTO.SourceTable.Equals(
            KnowledgeBaseSourceTable, StringComparison.OrdinalIgnoreCase))
        {
          semanticSearchRequestDTO.SourceTable = KnowledgeBaseSourceTable;
        }
        else
        {
          throw new ApplicationValidationException(new[]
          {
                        "SourceTable must be FAQs or KnowledgeBaseArticles."
                    });
        }
      }

      // Check whether the required Collection exists.
      if (!await _vectorRepository.IndexExistsAsync(cancellationToken))
      {
        throw new ApplicationValidationException(new[]
        {
                    "Build the index before searching."
                });
      }

      // Generate an Embedding only for the customer's query.
      // The FAQ and Article Embeddings are already stored.
      EmbeddingResponseDTO queryEmbedding =
          await _embeddingService.GenerateAsync(semanticSearchRequestDTO.Query, cancellationToken);

      // Ensure that the Query Embedding is compatible
      // with the stored Embeddings.
      ValidateEmbedding(queryEmbedding);

      // Perform Vector Similarity Search with optional filters.
      return await _vectorRepository.SearchAsync(
          queryEmbedding.Vector,
          _settings.MaximumResults,
          _settings.MinimumSimilarityScore,
          sourceTable: semanticSearchRequestDTO.SourceTable,
          category: semanticSearchRequestDTO.Category,
          cancellationToken: cancellationToken);
    }

    // Validates both stored Embeddings and Query Embeddings.
    private void ValidateEmbedding(EmbeddingResponseDTO item)
    {
      if (
          // Validate the Embedding provider.
          item.Provider != _settings.EmbeddingProvider ||

          // Validate the Embedding Model or deployment.
          item.Model != _settings.EmbeddingModel ||

          // Validate the reported dimensions.
          item.Dimensions != _settings.Dimensions ||

          // Validate the actual vector length.
          item.Vector.Length != _settings.Dimensions ||

          // Reject zero vectors because Cosine Similarity
          // is undefined for a zero-magnitude vector.
          item.Vector.All(value => value == 0))
      {
        throw new ApplicationValidationException(new[]
        {
                    "Embedding is incompatible with the configured index. " +
                    "Check the Embedding profile and rebuild a compatible index."
                });
      }
    }
  }
}

