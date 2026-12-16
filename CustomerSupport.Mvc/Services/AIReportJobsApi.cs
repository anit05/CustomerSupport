using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Services
{
    // Reuses ApiClient for authentication, token refresh and API response handling.
    public sealed class AIReportJobsApi : IAIReportJobsApi
    {
        private const string Route = "api/ai/jobs";
        private readonly IApiClient _api;

        public AIReportJobsApi(IApiClient api)
        {
            _api = api;
        }

        public Task<ApiResult<AIReportJob>> SubmitAsync(int ticketId, CancellationToken ct = default)
        {
            return _api.SendAsync<AIReportJob>(HttpMethod.Post, Route, new { ticketId }, ct: ct);
        }

        public Task<ApiResult<List<AIReportJob>>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
        {
            return _api.GetAsync<List<AIReportJob>>($"{Route}?pageNumber={pageNumber}&pageSize={pageSize}", ct);
        }

        public Task<ApiResult<AIReportJob>> GetAsync(Guid id, CancellationToken ct = default)
        {
            return _api.GetAsync<AIReportJob>($"{Route}/{id:D}", ct);
        }

        public Task<ApiResult<AIReportJob>> CancelAsync(Guid id, CancellationToken ct = default)
        {
            return _api.SendAsync<AIReportJob>(HttpMethod.Post, $"{Route}/{id:D}/cancel", ct: ct);
        }
    }
}
