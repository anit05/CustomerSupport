using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Domain.Entities;

namespace CustomerSupport.Application.Interfaces.Repositories
{
  // Defines the database operations required to manage background AI jobs.
  public interface IAIReportJobRepository
  {
    // Create a new AI report job with Queued status.
    Task AddAsync(AIReportJob job, CancellationToken ct);

    // Retrieve a specific job using its ID and the authenticated user's ID.
    // Prevents users from accessing jobs belonging to other users.
    Task<AIReportJob?> GetOwnedAsync(Guid id, int userId, CancellationToken ct);

    // Retrieve the user's job history using pagination.
    // Includes Queued, Running, Completed, Failed and Cancelled jobs.
    Task<IReadOnlyList<AIReportJob>> GetAllForUserAsync(
        int userId, int skip, int take, CancellationToken ct);

    // Count the number of jobs submitted by the user on the specified day.
    // Used to enforce the daily job submission limit.
    Task<int> CountTodayAsync(int userId, DateTime day, CancellationToken ct);

    // Count the user's Queued and Running jobs.
    // Used to limit the number of unfinished jobs per user.
    Task<int> CountOutstandingAsync(int userId, CancellationToken ct);

    // Retrieve and claim the next available Queued job.
    // Change its status to Running and record the starting time.
    // Return null if no Queued job is available.
    Task<AIReportJob?> ClaimNextAsync(CancellationToken ct);

    // Check whether the specified job is still in Running status.
    // Used by the background worker to detect cancellation.
    Task<bool> IsRunningAsync(Guid id, CancellationToken ct);

    // Save the AI provider, model, system prompt and user prompt
    // before sending the request to the AI model.
    // Update only if the job is still Running.
    Task<bool> SavePromptAsync(
        Guid id,
        string provider,
        string? model,
        string systemPrompt,
        string userPrompt,
        CancellationToken ct);

    // Save the generated AI report, model information and token usage.
    // Change the job status to Completed and record the completion time.
    // Update only if the job is still Running.
    Task<bool> CompleteAsync(Guid id, AIReportResultDTO result, CancellationToken ct);

    // Store the error message and change the job status to Failed.
    // Update only if the job is still Running.
    Task<bool> FailAsync(Guid id, string message, CancellationToken ct);

    // Cancel a Queued or Running job belonging to the specified user.
    // Change its status to Cancelled and record the finishing time.
    Task<bool> CancelAsync(Guid id, int userId, CancellationToken ct);

    // Reset interrupted Running jobs to Queued when the application restarts.
    // This allows the BackgroundService to process these jobs again.
    Task RecoverInterruptedJobsAsync(CancellationToken ct);
  }
}
