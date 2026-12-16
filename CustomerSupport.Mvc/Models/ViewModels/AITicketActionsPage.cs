using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class AITicketActionsPage
    {
        public string Message { get; set; } = string.Empty;
        public string? Feedback { get; set; }
        public string? LoadError { get; set; }
        public List<AIToolApproval> Approvals { get; set; } = [];
        public AIToolApproval? SelectedApproval { get; set; }
    }
}
