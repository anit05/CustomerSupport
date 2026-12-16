using System.ComponentModel.DataAnnotations;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class AITicketActionDecisionForm
    {
        [Required]
        public Guid? ApprovalId { get; set; }

        // A missing decision must not be treated as a rejection.
        [Required]
        public bool? IsApproved { get; set; }
    }
}
