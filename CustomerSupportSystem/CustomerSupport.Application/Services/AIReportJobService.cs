using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Helpers;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Application.Mappings;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;
using Microsoft.Extensions.Options;
using CustomerSupport.Application.Configurations;

namespace CustomerSupport.Application.Services
{
  // Handles the business logic for submitting, retrieving,
  // and cancelling background AI report jobs.
  public sealed class AIReportJobService : IAIReportJobService
  {
    // Repository used to manage AI report jobs in the database.
    private readonly IAIReportJobRepository _jobs;

    // Repository used to retrieve support ticket information.
    private readonly ITicketRepository _tickets;

    // Helper used to retrieve and validate the authenticated user.
    private readonly AIToolApprovalValidator _validator;

    // Configuration settings containing AI job submission limits.
    private readonly AIJobSettings _settings;

    // Inject the required dependencies using Dependency Injection.
    public AIReportJobService(
        IAIReportJobRepository jobs,
        ITicketRepository tickets,
        AIToolApprovalValidator validator,
        IOptions<AIJobSettings> options)
    {
      _jobs = jobs;
      _tickets = tickets;
      _validator = validator;
      _settings = options.Value;
    }

    // Retrieve the currently logged-in user and ensure
    // that the user is an active Administrator.
    private async Task<User> GetAdministratorAsync(CancellationToken ct)
    {
      // Retrieve and validate the authenticated user.
      var user = await _validator.GetCurrentUserAsync(ct);

      // Only Administrators are permitted to manage AI report jobs.
      if (user.RoleId != RoleType.Administrator)
      {
        throw new BusinessRuleException("Action not permitted.");
      }

      // Return the validated Administrator information.
      return user;
    }

    // Submit a new AI report job for background processing.
    public async Task<AIReportJobResponseDTO> SubmitAsync(
        CreateAIReportJobRequestDTO request, CancellationToken ct)
    {
      // Ensure the currently logged-in user is an Administrator.
      var user = await GetAdministratorAsync(ct);

      // Retrieve the support ticket for which the report is requested.
      // Disable change tracking because we are not modifying the ticket.
      var ticket = await _tickets.GetByIdAsync(request.TicketId, trackChanges: false);

      // Prevent job creation if the requested ticket does not exist.
      if (ticket is null)
      {
        throw new NotFoundException("Ticket not found.");
      }

      // Capture the current UTC date and time.
      DateTime now = DateTime.UtcNow;

      // Count the number of jobs submitted by this Administrator today.
      int todayCount = await _jobs.CountTodayAsync(user.Id, now.Date, ct);

      // Reject the request if the Administrator has already reached
      // the maximum number of jobs allowed per day.
      if (todayCount >= _settings.DailyQuota)
      {
        throw new AIJobQuotaExceededException("Daily report quota reached.");
      }

      // Count the Administrator's Queued and Running jobs.
      int outstandingCount = await _jobs.CountOutstandingAsync(user.Id, ct);

      // Reject the request if too many unfinished jobs already exist.
      if (outstandingCount >= _settings.MaxOutstandingJobs)
      {
        throw new AIJobQuotaExceededException("Too many active report jobs.");
      }

      // Create a new AI report job.
      var job = new AIReportJob
      {
        // Generate a unique identifier for the job.
        Id = Guid.NewGuid(),

        // Store the ID of the Administrator submitting the job.
        UserId = user.Id,

        // Store the ID of the ticket to be analyzed.
        TicketId = ticket.Id,

        // The job initially waits for background processing.
        Status = AIJobStatus.Queued,

        // Store the job creation date and time.
        CreatedAt = now,

        // Record who created the job for auditing purposes.
        CreatedBy = user.Id
      };

      // Save the new job in the SQL Server database.
      await _jobs.AddAsync(job, ct);

      // Convert the job entity into a response DTO.
      // Return the job details without waiting for AI processing.
      // The BackgroundService will process the job independently.
      return AIReportJobMapper.ToResponse(job);
    }

    // Retrieve the authenticated Administrator's job history.
    // Pagination prevents returning too many records in a single response.
    public async Task<IReadOnlyList<AIReportJobResponseDTO>> GetAllAsync(
        int pageNumber, int pageSize, CancellationToken ct)
    {
      // Ensure the currently logged-in user is an Administrator.
      var user = await GetAdministratorAsync(ct);

      // Validate the pagination parameters:
      // 1. Page number must be at least 1.
      // 2. Page size must be between 1 and 100.
      if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
      {
        throw new ApplicationValidationException(
            ["Provide a valid page number and page size (1 to 100)."]);
      }

      // Calculate how many records should be skipped.
      // Example: PageNumber = 3 and PageSize = 10.
      // Skip the first 20 records and retrieve the next 10 records.
      int skip = (pageNumber - 1) * pageSize;

      // Retrieve the requested page of jobs belonging to this Administrator.
      // The repository returns jobs in descending order of creation time.
      var jobs = await _jobs.GetAllForUserAsync(user.Id, skip, pageSize, ct);

      // Convert each job entity into a response DTO and return the resulting list.
      return jobs.Select(AIReportJobMapper.ToResponse).ToList();
    }

    // Retrieve the current status and details of a specific AI report job.
    public async Task<AIReportJobResponseDTO> GetAsync(Guid id, CancellationToken ct)
    {
      // Ensure the currently logged-in user is an Administrator.
      var user = await GetAdministratorAsync(ct);

      // Retrieve the job using both the Job ID and User ID.
      // Throw an exception if the job does not exist
      // or belongs to another Administrator.
      var job = await _jobs.GetOwnedAsync(id, user.Id, ct)
          ?? throw new NotFoundException("Job not found.");

      // Return the current job details, including the generated
      // AI report if the job has been successfully completed.
      return AIReportJobMapper.ToResponse(job);
    }

    // Cancel a previously submitted background AI report job.
    public async Task<AIReportJobResponseDTO> CancelAsync(
        Guid id, CancellationToken ct)
    {
      // Ensure the currently logged-in user is an Administrator.
      var user = await GetAdministratorAsync(ct);

      // Verify that the requested job exists and belongs to this user.
      // The discard (_) is used because we only need to verify ownership.
      _ = await _jobs.GetOwnedAsync(id, user.Id, ct)
          ?? throw new NotFoundException("Job not found.");

      // Attempt to cancel the job.
      // Only Queued and Running jobs can be cancelled.
      // Completed, Failed and Cancelled jobs remain unchanged.
      await _jobs.CancelAsync(id, user.Id, ct);

      // Retrieve the latest job information from the database.
      // The job may have completed before cancellation could succeed.
      var job = await _jobs.GetOwnedAsync(id, user.Id, ct)
          ?? throw new NotFoundException("Job not found.");

      // Convert the latest job information into a response DTO.
      return AIReportJobMapper.ToResponse(job);
    }
  }
}
