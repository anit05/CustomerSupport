using CustomerSupport.Application.DTOs.AIJobs;

namespace CustomerSupport.Application.Interfaces.Services
{
  // Defines the operations required to manage background AI report jobs.
  public interface IAIReportJobService
  {
    // Validate the user's request and create a new job with Queued status.
    // Return the job details without waiting for AI report generation.
    Task<AIReportJobResponseDTO> SubmitAsync(
        CreateAIReportJobRequestDTO request, CancellationToken ct);

    // Retrieve the currently logged-in user's job history using pagination.
    // Includes Queued, Running, Completed, Failed and Cancelled jobs.
    Task<IReadOnlyList<AIReportJobResponseDTO>> GetAllAsync(
        int pageNumber, int pageSize, CancellationToken ct);

    // Retrieve a specific job belonging to the currently logged-in user.
    // Return its current status and the generated report, if completed.
    Task<AIReportJobResponseDTO> GetAsync(Guid id, CancellationToken ct);

    // Cancel a Queued or Running job belonging to the current user.
    // Return the updated job details after processing the cancellation request.
    Task<AIReportJobResponseDTO> CancelAsync(Guid id, CancellationToken ct);
  }
}
