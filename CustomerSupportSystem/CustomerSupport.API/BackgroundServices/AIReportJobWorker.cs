using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;
using Microsoft.Extensions.Options;

namespace CustomerSupport.API.BackgroundServices
{
  // Processes AI report jobs independently of HTTP requests.
  public sealed class AIReportJobWorker : BackgroundService
  {
    // Used to resolve scoped services from the background worker.
    private readonly IServiceScopeFactory _scopeFactory;

    // Used to record processing information and errors.
    private readonly ILogger<AIReportJobWorker> _logger;

    // Contains the configured AI processing timeout.
    private readonly AISettings _settings;

    public AIReportJobWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<AIReportJobWorker> logger,
        IOptions<AISettings> options)
    {
      _scopeFactory = scopeFactory;
      _logger = logger;
      _settings = options.Value;
    }

    // Continuously check the database for Queued jobs.
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
      // Recover interrupted jobs when the worker starts.
      bool recoveryNeeded = true;

      while (!stoppingToken.IsCancellationRequested)
      {
        try
        {
          // Create a scope to resolve the scoped repository.
          await using var scope = _scopeFactory.CreateAsyncScope();

          var jobs = scope.ServiceProvider
              .GetRequiredService<IAIReportJobRepository>();

          // Reset interrupted Running jobs to Queued.
          // Recovery is performed at startup or after an unexpected error.
          if (recoveryNeeded)
          {
            await jobs.RecoverInterruptedJobsAsync(stoppingToken);
            recoveryNeeded = false;
          }

          // Claim the oldest Queued job and mark it as Running.
          var job = await jobs.ClaimNextAsync(stoppingToken);

          if (job is not null)
          {
            // Process the job only if it is still Running in the retrieved job information.
            if (job.Status == AIJobStatus.Running)
            {
              await ProcessJobAsync(jobs, job, stoppingToken);
            }

            // Immediately check for the next available job.
            continue;
          }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
          // Stop the worker when the application shuts down.
          break;
        }
        catch (Exception ex)
        {
          // Recover any interrupted jobs during the next iteration.
          recoveryNeeded = true;

          // Log the error without exposing sensitive information.
          _logger.LogError(
              "Queue processing failed: {ErrorType}",
              ex.GetType().Name);
        }

        // Wait before checking again if no job is available
        // or an unexpected error has occurred.
        try
        {
          await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
          break;
        }
      }
    }

    // Process an individual AI report job.
    private async Task ProcessJobAsync(
        IAIReportJobRepository jobs,
        AIReportJob job,
        CancellationToken stoppingToken)
    {
      // Create a cancellation source linked to application shutdown.
      using var timeout = CancellationTokenSource
          .CreateLinkedTokenSource(stoppingToken);

      // Request cancellation when the configured timeout is reached.
      timeout.CancelAfter(
          TimeSpan.FromSeconds(_settings.TimeoutSeconds));

      try
      {
        // Generate the report while monitoring job cancellation.
        var result = await GenerateWithMonitoringAsync(jobs, job, timeout);

        // Do not save the report if cancellation was requested.
        timeout.Token.ThrowIfCancellationRequested();

        // Save the report and mark the job as Completed.
        // The repository updates only jobs that are still Running.
        bool completed = await jobs.CompleteAsync(job.Id, result, timeout.Token);

        // Log the job details and AI usage information
        // after successfully saving the generated report.
        if (completed)
        {
          _logger.LogInformation(
              "Report completed. JobId={JobId}, UserId={UserId}, " +
              "Provider={Provider}, Model={Model}, " +
              "InputTokens={InputTokens}, OutputTokens={OutputTokens}",
              job.Id,
              job.UserId,
              result.Provider,
              result.Model,
              result.InputTokens,
              result.OutputTokens);
        }
      }
      catch (OperationCanceledException)
          when (stoppingToken.IsCancellationRequested)
      {
        // Leave the unfinished job in Running status.
        // It will be recovered when the application restarts.
        _logger.LogInformation(
            "Application stopped before report completion.");
      }
      catch (OperationCanceledException)
      {
        // Mark the job as Failed only if it is still Running.
        // A job already cancelled by the Administrator remains Cancelled.
        await jobs.FailAsync(
            job.Id,
            "Report generation cancelled or timed out.",
            stoppingToken);

        _logger.LogInformation(
            "Report generation cancelled or timed out.");
      }
      catch (Exception ex)
      {
        // Mark the job as Failed and store a safe error message.
        await jobs.FailAsync(
            job.Id,
            "Report generation failed.",
            stoppingToken);

        _logger.LogWarning(
            "Report generation failed: {ErrorType}",
            ex.GetType().Name);
      }
    }

    // Generate the AI report and monitor job cancellation.
    private async Task<AIReportResultDTO> GenerateWithMonitoringAsync(
        IAIReportJobRepository jobs,
        AIReportJob job,
        CancellationTokenSource timeout)
    {
      // Create a separate scope for the report generator.
      // This ensures that report generation and status monitoring
      // use different DbContext instances.
      await using var scope = _scopeFactory.CreateAsyncScope();

      var generator = scope.ServiceProvider
          .GetRequiredService<IAIReportGenerator>();

      // Start report generation without immediately awaiting it.
      // This allows us to monitor the job while AI is processing.
      var generation = generator.GenerateAsync(job, timeout.Token);

      try
      {
        // Continue checking until report generation finishes.
        while (!generation.IsCompleted)
        {
          // Wait until generation finishes or two second passes.
          await Task.WhenAny(
              generation,
              Task.Delay(TimeSpan.FromSeconds(2), timeout.Token));

          // Stop monitoring if report generation has finished.
          if (generation.IsCompleted)
          {
            break;
          }

          // Check for application shutdown or processing timeout.
          timeout.Token.ThrowIfCancellationRequested();

          // Check whether the job is still Running in the database.
          if (!await jobs.IsRunningAsync(job.Id, timeout.Token))
          {
            // Request cancellation of the ongoing AI operation.
            timeout.Cancel();
            break;
          }
        }

        // Return the report or propagate any generation exception.
        return await generation;
      }
      catch
      {
        // If monitoring fails, request cancellation of generation.
        timeout.Cancel();

        try
        {
          // Ensure generation finishes before disposing its scope.
          await generation;
        }
        catch
        {
          // Preserve the original exception.
        }

        // Pass the original exception to ProcessJobAsync.
        throw;
      }
    }
  }
}
