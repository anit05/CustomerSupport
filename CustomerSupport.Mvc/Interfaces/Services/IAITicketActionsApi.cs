using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Interfaces.Services
{
    public interface IAITicketActionsApi
    {
        Task<ApiResult<AITicketActionReply>> ProcessAsync(
            string message, CancellationToken ct = default);

        Task<ApiResult<List<AIToolApproval>>> GetApprovalsAsync(
            CancellationToken ct = default);

        Task<ApiResult<AIToolApproval>> DecideAsync(
            Guid approvalId, bool isApproved, CancellationToken ct = default);
    }
}
