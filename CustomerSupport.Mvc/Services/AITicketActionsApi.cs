using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Services
{
    // Reuse ApiClient for the API URL, JWT, token refresh and ApiResponse wrapper.
    public sealed class AITicketActionsApi : IAITicketActionsApi
    {
        private readonly IApiClient _api;
        private const string Route = "api/ai/ticket-actions";

        public AITicketActionsApi(IApiClient api)
        {
            _api = api;
        }

        // Ask AI to prepare a proposal, not to execute the business operation.
        public Task<ApiResult<AITicketActionReply>> ProcessAsync(
            string message, CancellationToken ct = default)
        {
            return _api.SendAsync<AITicketActionReply>(
                HttpMethod.Post, Route, new { message }, ct: ct);
        }

        // Retrieve only the approvals belonging to the current API user.
        public Task<ApiResult<List<AIToolApproval>>> GetApprovalsAsync(
            CancellationToken ct = default)
        {
            return _api.GetAsync<List<AIToolApproval>>($"{Route}/approvals", ct);
        }

        // Send only the saved approval ID and explicit human decision.
        public Task<ApiResult<AIToolApproval>> DecideAsync(
            Guid approvalId, bool isApproved, CancellationToken ct = default)
        {
            return _api.SendAsync<AIToolApproval>(HttpMethod.Post,
                $"{Route}/decision", new { approvalId, isApproved }, ct: ct);
        }
    }
}
