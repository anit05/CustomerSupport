using System.ComponentModel.DataAnnotations;
using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    // Only the ticket ID is sent when creating a job.
    public sealed class AIReportJobForm
    {
        [Range(1, int.MaxValue, ErrorMessage = "Enter a valid positive ticket ID.")]
        public int TicketId { get; set; }
    }

    public sealed class AIReportJobsPage
    {
        public int? TicketId { get; set; }
        public List<AIReportJob> Jobs { get; set; } = [];
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? LoadError { get; set; }
        // The API returns a list, not a total count. A full page may have a next page.
        public bool HasNextPage => LoadError is null && Jobs.Count == PageSize;
    }

    public sealed class AIReportJobDetailsPage
    {
        public Guid JobId { get; set; }
        public AIReportJob? Job { get; set; }
        public string? LoadError { get; set; }
    }
}
