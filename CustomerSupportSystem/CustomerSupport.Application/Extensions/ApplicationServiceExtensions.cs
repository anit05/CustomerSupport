using CustomerSupport.Application.Helpers;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Application.Models;
using CustomerSupport.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerSupport.Application.Extensions
{
  public static class ApplicationServiceExtensions
  {
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
      services.AddScoped<IProductService, ProductService>();
      services.AddScoped<ITicketCategoryService, TicketCategoryService>();
      services.AddScoped<IMasterDataService, MasterDataService>();
      services.AddScoped<IAuthService, AuthService>();
      services.AddScoped<ITicketService, TicketService>();
      // Register the Ticket Attachment Application Service.
      services.AddScoped<ITicketAttachmentService, TicketAttachmentService>();

      // Knowledge Base and FAQ Application Services.
      services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
      services.AddScoped<IFAQService, FAQService>();

      // One AI coordinator replaces the earlier experimental services.
      services.AddScoped<ITicketAIService, TicketAIService>();
      // Add beside the existing ITicketAIService registration.
      services.AddScoped<IAIConversationService, AIConversationService>();
      services.AddScoped<IAIUserMemoryService, AIUserMemoryService>();
      // Register the service for streaming AI replies
      services.AddScoped<IAIConversationStreamingService, AIConversationStreamingService>();
      // Register the ticket tools that call our existing
      // ITicketService for database operations.
      services.AddScoped<IAITicketReadTools, AITicketReadTools>();

      // Register the common factory responsible for:
      // 1. Creating the AI ticket function definitions.
      // 2. Configuring automatic function invocation.
      //
      // Both AIConversationService and AIConversationStreamingService
      // will receive this factory through constructor injection.
      services.AddScoped<AITicketToolFactory>();


      services.AddScoped<AIToolApprovalValidator>();
      services.AddScoped<AIToolApprovalPreparationHelper>();
      services.AddScoped<IAIToolApprovalService, AIToolApprovalService>();
      services.AddScoped<IAITicketWriteTools, AITicketWriteTools>();
      services.AddScoped<AITicketActionToolFactory>();
      services.AddScoped<IAITicketActionService, AITicketActionService>();
      services.AddScoped<IAIReportJobService, AIReportJobService>();
      services.AddScoped<IAIReportGenerator, AIReportGenerator>();

      // Register the Embedding Application Service.
      services.AddScoped<IAIEmbeddingService, AIEmbeddingService>();

      // Register the in-memory search index as a Singleton.
      // The same index object will be shared across all HTTP requests
      // throughout the lifetime of the application.
      // This allows one request to store the question Embeddings
      // and subsequent requests to retrieve them.
      services.AddSingleton<InMemorySemanticSearchIndex>();

      // Register the Semantic Search Service as a Scoped service.
      // A separate service instance will be created for each HTTP request.
      // Each service instance will use the same Singleton search index.
      services.AddScoped<ISemanticSearchService, SemanticSearchService>();


      return services;
    }
  }
}
