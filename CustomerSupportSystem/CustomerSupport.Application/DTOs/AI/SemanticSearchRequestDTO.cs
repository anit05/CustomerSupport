using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.AI
{
    public sealed class SemanticSearchRequestDTO
    {
        // Natural-language search query entered by the customer.
        [Required]
        [StringLength(4000)]
        public string Query { get; set; } = string.Empty;

        // Optional filter based on the original database table.
        // Examples: FAQs or KnowledgeBaseArticles.
        [StringLength(100)]
        public string? SourceTable { get; set; }

        // Optional filter based on the business category.
        // Examples: CRM Application, ECommerce Application, Accounting Application, HR Application.
        [StringLength(100)]
        public string? Category { get; set; }
    }
}
