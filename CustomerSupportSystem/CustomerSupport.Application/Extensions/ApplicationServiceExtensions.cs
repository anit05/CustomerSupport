using CustomerSupport.Application.Interfaces.Services;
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

      return services;
    }
  }
}
