using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.AIJobs
{
  public sealed class CreateAIReportJobRequestDTO
  {
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }
  }
}