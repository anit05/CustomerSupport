using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Interfaces.Services
{
    // MVC contract for the four background report job endpoints.
    public interface IAIReportJobsApi
    {
        Task<ApiResult<AIReportJob>> SubmitAsync(int ticketId, CancellationToken ct = default);
        Task<ApiResult<List<AIReportJob>>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default);
        Task<ApiResult<AIReportJob>> GetAsync(Guid id, CancellationToken ct = default);
        Task<ApiResult<AIReportJob>> CancelAsync(Guid id, CancellationToken ct = default);
    }
}
