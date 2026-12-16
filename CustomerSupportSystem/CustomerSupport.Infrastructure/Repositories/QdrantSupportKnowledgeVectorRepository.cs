using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.DTOs.AI;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Models;
using CustomerSupport.Infrastructure.Entities.VectorData;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.VectorData;

namespace CustomerSupport.Infrastructure.Repositories
{
  public sealed class QdrantSupportKnowledgeVectorRepository : ISupportKnowledgeVectorRepository
  {
    // Common Vector Store abstraction provided by
    // Microsoft.Extensions.VectorData.
    // At runtime, Dependency Injection provides the QdrantVectorStore implementation
    // registered in VectorStoreSetupExtensions.
    private readonly VectorStore _vectorStore;

    // Contains the configured Collection name, Embedding dimensions,
    // Embedding profile, and other Vector Store settings.
    private readonly VectorStoreSettings _settings;

    public QdrantSupportKnowledgeVectorRepository(
        VectorStore vectorStore,
        IOptions<VectorStoreSettings> options)
    {
      _vectorStore = vectorStore;
      _settings = options.Value;
    }

    // Defines the structure of our Vector Collection and returns
    // a reference through which we can perform Collection operations.
    //
    // This method does NOT physically create the Collection in Qdrant.
    // It only prepares the Collection definition and reference.
    private VectorStoreCollection<Guid, SupportKnowledgeVectorRecord> GetCollection()
    {
      // Define how each property of SupportKnowledgeVectorRecord
      // should be stored in the Vector Database.
      // This is similar to defining an Entity's mapping
      // using the Entity Framework Core Fluent API.
      VectorStoreCollectionDefinition definition = new()
      {
        Properties =
          [
              // KEY PROPERTY:
              // Identifies each Vector Record uniquely.
              // Qdrant stores this GUID as the Point ID.
              // We generate this GUID consistently using
              // the original table name and source record ID.
              new VectorStoreKeyProperty(
                        nameof(SupportKnowledgeVectorRecord.Id),
                        typeof(Guid)),

                    // DATA PROPERTY:
                    // Stores the primary key of the original
                    // FAQ or Knowledge Base Article in SQL Server.
                    // IsIndexed = true requests a Payload Index
                    // to support efficient filtering by SourceId.
                    new VectorStoreDataProperty(
                        nameof(SupportKnowledgeVectorRecord.SourceId),
                        typeof(int))
                    {
                        IsIndexed = true
                    },

                    // DATA PROPERTY:
                    // Stores the name of the original SQL Server table.
                    // Possible values: FAQs or KnowledgeBaseArticles.
                    // Request a Payload Index to support efficient
                    // filtering based on the original database table.
                    new VectorStoreDataProperty(
                        nameof(SupportKnowledgeVectorRecord.SourceTable),
                        typeof(string))
                    {
                        IsIndexed = true
                    },

                    // DATA PROPERTY:
                    // Stores the Product Name associated with the
                    // FAQ or Knowledge Base Article.
                    // Examples:
                    // CRM Application
                    // ECommerce Application
                    // Accounting Application
                    // HR Application
                    // General (when ProductId is NULL)
                    // Request a Payload Index to support efficient
                    // product-specific Metadata Filtering.
                    new VectorStoreDataProperty(
                        nameof(SupportKnowledgeVectorRecord.Category),
                        typeof(string))
                    {
                        IsIndexed = true
                    },

                    // DATA PROPERTY:
                    // Stores the original FAQ Question or
                    // Knowledge Base Article Title.
                    // This information will be returned to the
                    // client as part of the Semantic Search results.
                    new VectorStoreDataProperty(
                        nameof(SupportKnowledgeVectorRecord.Title),
                        typeof(string)),

                    // DATA PROPERTY:
                    // Stores the original FAQ Answer or
                    // Knowledge Base Article Content.
                    // Storing this information in Qdrant allows us
                    // to retrieve the content without querying SQL Server
                    // again for each matching Vector Record.
                    new VectorStoreDataProperty(
                        nameof(SupportKnowledgeVectorRecord.Content),
                        typeof(string)),

                    // VECTOR PROPERTY:
                    // Stores the numerical Embedding generated
                    // from the combined Title and Content.
                    // The number of dimensions is obtained from
                    // the VectorStore configuration.
                    // Example: 1536 dimensions when using the default
                    // output of OpenAI text-embedding-3-small.
                    new VectorStoreVectorProperty(
                        nameof(SupportKnowledgeVectorRecord.Embedding),
                        typeof(ReadOnlyMemory<float>),
                        _settings.Dimensions)
                    {
                        // Configure the Collection to use Cosine Similarity
                        // when comparing Query and Stored Embeddings.
                        DistanceFunction = DistanceFunction.CosineSimilarity
                    }
          ]
      };

      // Obtain a reference to the Collection using its configured name 
      // Example Collection name:
      // support_knowledge_openai_3_small_v1
      // Guid represents the type of the Vector Record's key.
      // SupportKnowledgeVectorRecord represents the storage model.
      //
      // IMPORTANT:
      // GetCollection() does NOT physically create the Collection.
      // It only returns an object through which we can perform
      // operations such as Collection creation, Upsert, and Search.
      return _vectorStore
          .GetCollection<Guid, SupportKnowledgeVectorRecord>(
              _settings.CollectionName,
              definition);
    }

    // Checks whether the configured Collection physically
    // exists in the Qdrant Vector Database.
    // Returns true if the Collection exists; otherwise, returns false.
    // This method only checks existence.
    // It does not create the Collection.
    public Task<bool> IndexExistsAsync(CancellationToken cancellationToken = default)
    {
      return _vectorStore.CollectionExistsAsync(
          _settings.CollectionName,
          cancellationToken);
    }

    // Inserts new Vector Records or updates existing Vector Records.
    // This method receives Application models containing
    // previously generated Embeddings.
    // It also ensures that the Collection exists in Qdrant
    // before attempting to store the Vector Records.
    public async Task UpsertAsync(
        IReadOnlyList<SupportKnowledgeEmbedding> records,
        CancellationToken cancellationToken = default)
    {
      // Create a list to hold the Infrastructure-specific
      // Vector Records that will be stored in Qdrant.
      List<SupportKnowledgeVectorRecord> points = new();

      // Convert each Application model into its corresponding
      // Infrastructure storage model.
      //
      // This keeps our Application Layer independent
      // of the Vector Database storage implementation.
      foreach (SupportKnowledgeEmbedding item in records)
      {
        points.Add(new SupportKnowledgeVectorRecord
        {
          // Copy the consistently generated GUID.
          // This becomes the Point ID in Qdrant.
          Id = item.Id,

          // Preserve the original SQL Server record ID
          // and the name of its source database table.
          SourceId = item.SourceId,
          SourceTable = item.SourceTable,

          // Copy the associated Product Name.
          // The value will be General if no product
          // is associated with the original record.
          Category = item.Category,

          // Copy the original FAQ Question and Answer
          // or Knowledge Base Article Title and Content.
          Title = item.Title,
          Content = item.Content,

          // Copy the previously generated Embedding.
          // No new Embedding is generated in this Repository.
          Embedding = item.Embedding
        });
      }

      // Obtain a reference to the configured Vector Collection.
      // At this point, the Collection definition is available,
      // but the Collection may not physically exist in Qdrant.
      using VectorStoreCollection<Guid, SupportKnowledgeVectorRecord> collection =
              GetCollection();

      // PHYSICAL COLLECTION CREATION HAPPENS HERE
      // EnsureCollectionExistsAsync() checks whether the
      // configured Collection already exists in Qdrant.

      // CASE 1: Collection does not exist.
      // The Qdrant Vector Store Connector creates the Collection
      // using the configured Collection name, Vector dimensions,
      // Distance Function, and supported Payload Index definitions.

      // CASE 2: Collection already exists.
      // The existing Collection is reused without recreating it
      // or deleting its existing Vector Records.

      // This ensures that the Collection is available before
      // we attempt to insert or update Vector Records.
      await collection.EnsureCollectionExistsAsync(cancellationToken);

      // Check whether there are any Vector Records to store.
      if (points.Count > 0)
      {
        // Upsert means Insert or Update.
        // If a Point with the specified GUID does not exist,
        // Qdrant inserts a new Point.
        // If a Point with the specified GUID already exists,
        // Qdrant updates the existing Point.
        await collection.UpsertAsync(points, cancellationToken);
      }
    }

    // Performs Vector Similarity Search in Qdrant using
    // the Embedding generated from the customer's search query.
    // Supports optional Metadata Filtering based on:
    // 1. SourceTable: FAQs or KnowledgeBaseArticles.
    // 2. Category: Product Name or General.
    public async Task<IReadOnlyList<SemanticSearchResultDTO>> SearchAsync(
            ReadOnlyMemory<float> queryVector,
            int maximumResults,
            double minimumSimilarityScore,
            string? sourceTable = null,
            string? category = null,
            CancellationToken cancellationToken = default)
    {
      // Obtain a reference to the configured Collection.
      using VectorStoreCollection<Guid, SupportKnowledgeVectorRecord> collection =
              GetCollection();

      // Configure additional options that control
      // how Vector Similarity Search is performed.
      VectorSearchOptions<SupportKnowledgeVectorRecord>
          options = new()
          {
            // Do not include the stored Embedding values
            // in the returned search results.
            IncludeVectors = false
          };

      // Determine whether the caller has provided a SourceTable Metadata Filter.
      bool hasSourceTable = !string.IsNullOrWhiteSpace(sourceTable);

      // Determine whether the caller has provided a Category Metadata Filter.
      bool hasCategory = !string.IsNullOrWhiteSpace(category);

      // CASE 1: Both Metadata Filters are provided.
      // Example:
      // SourceTable = FAQs
      // Category = ECommerce Application
      // Search only FAQs associated with the ECommerce Application.
      if (hasSourceTable && hasCategory)
      {
        options.Filter = record =>
            record.SourceTable == sourceTable &&
            record.Category == category;
      }

      // CASE 2: Only the SourceTable filter is provided.
      // Example: SourceTable = KnowledgeBaseArticles
      // Search only Knowledge Base Articles,
      // regardless of their associated products.
      else if (hasSourceTable)
      {
        options.Filter = record =>
            record.SourceTable == sourceTable;
      }

      // CASE 3: Only the Category filter is provided.
      // Example: Category = HR Application
      // Search both FAQs and Knowledge Base Articles
      // associated with the HR Application.
      else if (hasCategory)
      {
        options.Filter = record =>
            record.Category == category;
      }

      // CASE 4: Neither Metadata Filter is provided.
      // Search across all FAQs and Knowledge Base Articles,
      // regardless of their associated products.
      // No Filter Condition needed

      // Execute Vector Similarity Search in Qdrant.
      // queryVector:
      // Contains the Embedding generated from the search query.

      // top:
      // Specifies the maximum number of matching records
      // that should be returned.

      // options:
      // Contains the optional Metadata Filters and
      // controls whether stored Embeddings are returned.

      // The Qdrant Vector Store Connector translates this
      // common Search operation into a Qdrant-specific request.

      // Qdrant applies the specified Metadata Filters and
      // performs Vector Similarity Search using Cosine Similarity.

      IAsyncEnumerable<VectorSearchResult<SupportKnowledgeVectorRecord>>
              matches = collection.SearchAsync(
                  queryVector,
                  top: maximumResults,
                  options: options,
                  cancellationToken: cancellationToken);

      // Create a list to store the final Semantic Search results
      // that will be returned to the Application Layer.
      List<SemanticSearchResultDTO> results = new();

      // Asynchronously iterate through the matching
      // Vector Records returned by the Vector Store.
      await foreach (VectorSearchResult<SupportKnowledgeVectorRecord> match in matches)
      {
        // Ensure that the search result contains
        // a valid numerical Similarity Score.
        // Ignore results with missing scores, NaN,
        // positive Infinity, or negative Infinity.
        if (match.Score is not double score || !double.IsFinite(score))
        {
          continue;
        }

        // Cosine Similarity scores normally range
        // between -1.0 and +1.0.
        // Math.Clamp() restricts the score to this range.
        score = Math.Clamp(score, -1.0, 1.0);

        // Apply the configured minimum Similarity Score.
        // Example:
        // MinimumSimilarityScore = 0.40
        // A record with a score of 0.65 will be accepted.
        // A record with a score of 0.25 will be ignored.
        // This filtering is performed in our .NET application,
        // after receiving the search results from Qdrant.
        if (score < minimumSimilarityScore)
        {
          continue;
        }

        // Convert the Infrastructure storage record into
        // an Application-level SemanticSearchResultDTO.
        //
        // Return the Point ID, original source information,
        // Product Name, textual information, and Similarity Score.
        //
        // Do not return the actual Embedding values
        // because the client does not require them.
        results.Add(new SemanticSearchResultDTO
        {
          Id = match.Record.Id,
          SourceId = match.Record.SourceId,
          SourceTable = match.Record.SourceTable,
          Category = match.Record.Category,
          Title = match.Record.Title,
          Content = match.Record.Content,
          Score = score
        });
      }

      // Sort the accepted search results by Similarity Score
      // in descending order.
      // Records with higher Similarity Scores appear first,
      // followed by records with lower Similarity Scores.
      // The final number of results may be smaller than
      // maximumResults because some records may not satisfy
      // the minimum Similarity Score.
      return results
          .OrderByDescending(result => result.Score)
          .ToList();
    }
  }
}
