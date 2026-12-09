using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
  // Performs database operations required to manage background AI report jobs.
  public sealed class AIReportJobRepository : IAIReportJobRepository
  {
    // DbContext used to communicate with the SQL Server database.
    private readonly CustomerSupportDbContext _context;

    // Inject the DbContext using Dependency Injection.
    public AIReportJobRepository(CustomerSupportDbContext context)
    {
      _context = context;
    }

    // Save a new background job in the database.
    // This must complete before the API returns 202 Accepted.
    public async Task AddAsync(AIReportJob job, CancellationToken ct)
    {
      // Add the new job entity to the DbContext.
      await _context.AIReportJobs.AddAsync(job, ct);

      // Insert the job record into the database.
      await _context.SaveChangesAsync(ct);
    }

    // Retrieve a specific job belonging to the specified user.
    public Task<AIReportJob?> GetOwnedAsync(Guid id, int userId, CancellationToken ct)
    {
      // Disable change tracking because this is a read-only operation.
      // Match both the job ID and user ID to prevent users
      // from accessing jobs belonging to other users.
      return _context.AIReportJobs.AsNoTracking()
          .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
    }

    // Retrieve the user's job history using pagination.
    // Includes Queued, Running, Completed, Failed and Cancelled jobs.
    public async Task<IReadOnlyList<AIReportJob>> GetAllForUserAsync(
        int userId, int skip, int take, CancellationToken ct)
    {
      return await _context.AIReportJobs.AsNoTracking()

          // Retrieve only the jobs belonging to the specified user.
          .Where(x => x.UserId == userId)

          // Display the most recently created jobs first.
          .OrderByDescending(x => x.CreatedAt)

          // Ensure consistent ordering when creation timestamps are equal.
          .ThenByDescending(x => x.Id)

          // Skip the records belonging to previous pages.
          .Skip(skip)

          // Retrieve only the requested number of records.
          .Take(take)

          // Execute the query and return the results.
          .ToListAsync(ct);
    }

    // Count how many AI jobs a particular user has submitted on a given day.
    // This helps enforce the maximum number of jobs a user can submit per day.

    // All jobs submitted within the specified day are counted,
    // regardless of whether they are Queued, Running, Completed, Failed or Cancelled.
    public Task<int> CountTodayAsync(
        int userId, DateTime day, CancellationToken ct)
    {
      // The 'day' parameter represents the beginning of the specified day.
      // Example: 2026-12-06 00:00:00 UTC

      // Calculate the beginning of the following day by adding one day.
      // Example: 2026-12-07 00:00:00 UTC
      DateTime end = day.AddDays(1);

      // Count the jobs that satisfy all three conditions.
      return _context.AIReportJobs.CountAsync(
          x => x.UserId == userId && // Job belongs to the specified user.

               x.CreatedAt >= day && // Job was created on or after today's midnight.

               x.CreatedAt < end,    // Job was created before tomorrow's midnight.

          ct);
    }

    // Count the user's unfinished jobs.
    // Used to prevent a user from submitting too many jobs at once.
    public Task<int> CountOutstandingAsync(int userId, CancellationToken ct)
    {
      // Only Queued and Running jobs are considered unfinished.
      return _context.AIReportJobs.CountAsync(
          x => x.UserId == userId &&
               (x.Status == AIJobStatus.Queued ||
                x.Status == AIJobStatus.Running), ct);
    }

    // Retrieve and claim the next available job for background processing.
    public async Task<AIReportJob?> ClaimNextAsync(CancellationToken ct)
    {
      DateTime now = DateTime.UtcNow;

      // Find the oldest job that is waiting for processing.
      // Retrieve only its ID instead of loading the entire job entity.
      var id = await _context.AIReportJobs.AsNoTracking()
          .Where(x => x.Status == AIJobStatus.Queued)
          .OrderBy(x => x.CreatedAt)
          .ThenBy(x => x.Id)
          .Select(x => (Guid?)x.Id)
          .FirstOrDefaultAsync(ct);

      // Return null if there are no jobs waiting for processing.
      if (id is null)
      {
        return null;
      }

      // Capture the time when the job is about to be claimed.
      now = DateTime.UtcNow;

      // Atomically change the job status from Queued to Running.
      // Check the status again because another worker may have
      // claimed the job, or the user may have cancelled it.
      int changed = await _context.AIReportJobs
          .Where(x => x.Id == id.Value &&
                      x.Status == AIJobStatus.Queued)

          // ExecuteUpdateAsync directly updates the database
          // without loading or tracking the entity.
          .ExecuteUpdateAsync(s => s

              // Mark the job as Running.
              .SetProperty(x => x.Status, AIJobStatus.Running)

              // Record when background processing started.
              .SetProperty(x => x.StartedAtUtc, (DateTime?)now)

              // Update the modification timestamp.
              .SetProperty(x => x.UpdatedAt, (DateTime?)now), ct);

      // If no record was updated, the job could not be claimed.
      if (changed != 1)
      {
        return null;
      }

      // Retrieve and return the claimed job details
      // so the BackgroundService can start processing it.
      return await _context.AIReportJobs.AsNoTracking()
          .FirstOrDefaultAsync(x => x.Id == id.Value, ct);
    }

    // Check whether a specific job is still being processed.
    // Used by the BackgroundService to detect job cancellation.
    public Task<bool> IsRunningAsync(Guid id, CancellationToken ct)
    {
      // Return true only if the job exists and its status is Running.
      return _context.AIReportJobs.AnyAsync(
              x => x.Id == id &&
              x.Status == AIJobStatus.Running, ct);
    }

    // Save AI request information before communicating with the AI model.
    // This information is useful for auditing and troubleshooting.
    public async Task<bool> SavePromptAsync(
        Guid id,
        string provider,
        string? model,
        string systemPrompt,
        string userPrompt,
        CancellationToken ct)
    {
      DateTime now = DateTime.UtcNow;

      // Update the job only if it is still in Running status.
      int changed = await _context.AIReportJobs
          .Where(x => x.Id == id && x.Status == AIJobStatus.Running)
          .ExecuteUpdateAsync(s => s

              // Store the configured AI provider and model.
              .SetProperty(x => x.Provider, provider)
              .SetProperty(x => x.Model, model)

              // Store the system and user prompts prepared for the AI request.
              .SetProperty(x => x.SystemPrompt, systemPrompt)
              .SetProperty(x => x.UserPrompt, userPrompt)

              // Update the modification timestamp.
              .SetProperty(x => x.UpdatedAt, (DateTime?)now), ct);

      // Return true if the job was successfully updated.
      // Return false if the job is no longer Running.
      return changed == 1;
    }

    // Save the generated AI report and mark the job as Completed.
    public async Task<bool> CompleteAsync(
        Guid id, AIReportResultDTO result, CancellationToken ct)
    {
      DateTime now = DateTime.UtcNow;

      // Save the result only if the job is still Running.
      // This prevents the worker from overwriting a Cancelled job.
      int changed = await _context.AIReportJobs
          .Where(x => x.Id == id && x.Status == AIJobStatus.Running)
          .ExecuteUpdateAsync(s => s

              // Mark the job as successfully completed.
              .SetProperty(x => x.Status, AIJobStatus.Completed)

              // Store the analysis report generated by the AI model.
              .SetProperty(x => x.Result, result.Text)

              // Store the AI provider and model information.
              .SetProperty(x => x.Provider, result.Provider)
              .SetProperty(x => x.Model, result.Model)

              // Store the token usage reported by the AI provider.
              .SetProperty(x => x.InputTokens, result.InputTokens)
              .SetProperty(x => x.OutputTokens, result.OutputTokens)

              // Record the completion and modification timestamps.
              .SetProperty(x => x.FinishedAtUtc, (DateTime?)now)
              .SetProperty(x => x.UpdatedAt, (DateTime?)now), ct);

      // Return true if the report was successfully saved.
      // The report and Completed status are saved together.
      return changed == 1;
    }

    // Mark a background job as Failed when processing cannot be completed.
    public async Task<bool> FailAsync(
        Guid id, string message, CancellationToken ct)
    {
      DateTime now = DateTime.UtcNow;

      // Update only Running jobs to prevent overwriting
      // a Completed, Cancelled or previously Failed job.
      int changed = await _context.AIReportJobs
          .Where(x => x.Id == id && x.Status == AIJobStatus.Running)
          .ExecuteUpdateAsync(s => s

              // Indicate that report generation has failed.
              .SetProperty(x => x.Status, AIJobStatus.Failed)

              // Store a safe, user-friendly error message.
              .SetProperty(x => x.ErrorMessage, message)

              // Record when processing ended.
              .SetProperty(x => x.FinishedAtUtc, (DateTime?)now)
              .SetProperty(x => x.UpdatedAt, (DateTime?)now), ct);

      // Return true if the job was successfully marked as Failed.
      return changed == 1;
    }

    // Cancel a background job belonging to the specified user.
    public async Task<bool> CancelAsync(
        Guid id, int userId, CancellationToken ct)
    {
      DateTime now = DateTime.UtcNow;

      // Ensure the job belongs to the specified user
      // and is currently Queued or Running.
      // Completed, Failed and Cancelled jobs cannot be cancelled.
      int changed = await _context.AIReportJobs
          .Where(x => x.Id == id && x.UserId == userId &&
                    (x.Status == AIJobStatus.Queued ||
                     x.Status == AIJobStatus.Running))
          .ExecuteUpdateAsync(s => s

              // Mark the job as Cancelled.
              .SetProperty(x => x.Status, AIJobStatus.Cancelled)

              // Record when the job was cancelled.
              .SetProperty(x => x.FinishedAtUtc, (DateTime?)now)

              // Record who cancelled the job and when.
              .SetProperty(x => x.UpdatedAt, (DateTime?)now)
              .SetProperty(x => x.UpdatedBy, (int?)userId), ct);

      // Return true if the job was successfully cancelled.
      // Return false if the job was not eligible for cancellation.
      return changed == 1;
    }

    // Recover jobs interrupted by an unexpected application shutdown.
    // This method is called during startup before processing new jobs.
    public async Task RecoverInterruptedJobsAsync(CancellationToken ct)
    {
      // Find jobs that were left in Running status
      // when the application previously stopped.
      await _context.AIReportJobs
          .Where(x => x.Status == AIJobStatus.Running)
          .ExecuteUpdateAsync(setters => setters

              // Reset the status to Queued so the BackgroundService
              // can claim and process these jobs again.
              .SetProperty(x => x.Status, AIJobStatus.Queued)

              // Clear the previous execution timestamps
              // because processing will start again.
              .SetProperty(x => x.StartedAtUtc, (DateTime?)null)
              .SetProperty(x => x.FinishedAtUtc, (DateTime?)null)

              // Clear any previous error message.
              .SetProperty(x => x.ErrorMessage, (string?)null)

              // Record when the interrupted job was recovered.
              .SetProperty(x => x.UpdatedAt, DateTime.UtcNow),

              ct);
    }
  }
}
