using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Domain.Entities;

namespace CustomerSupport.Application.Interfaces.Services
{
  // Defines the contract for generating AI-powered ticket analysis reports.
  public interface IAIReportGenerator
  {
    // Retrieve the ticket information associated with the job,
    // prepare the prompt and communicate with the configured AI model.
    // Return the generated report, provider, model and token usage details.

    // AIReportJob job
    // Contains the job details, including the Ticket ID and User ID.

    // CancellationToken ct
    // Used to cancel report generation when the job is cancelled,
    // the configured timeout is reached or the application is shutting down.
    Task<AIReportResultDTO> GenerateAsync(AIReportJob job, CancellationToken ct);
  }
}
