using CustomerSupport.Application.DTOs.AIJobs;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;
namespace CustomerSupport.Application.Mappings
{
  public static class AIReportJobMapper
  {
    public static AIReportJobResponseDTO ToResponse(AIReportJob job)
    {
      return new AIReportJobResponseDTO
      {
        JobId = job.Id,
        TicketId = job.TicketId,
        Status = job.Status.ToString(),
        CreatedAtUtc = job.CreatedAt,
        StartedAtUtc = job.StartedAtUtc,
        FinishedAtUtc = job.FinishedAtUtc,
        Provider = job.Provider,
        Model = job.Model,
        InputTokens = job.InputTokens,
        OutputTokens = job.OutputTokens,
        Result = job.Status == AIJobStatus.Completed ? job.Result : null,
        ErrorMessage = job.ErrorMessage
      };
    }
  }
}
