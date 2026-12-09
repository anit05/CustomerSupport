using System.ComponentModel.DataAnnotations;
namespace CustomerSupport.Application.DTOs.ToolCalling
{
    public sealed class AIToolApprovalDecisionRequestDTO
    {
        // Identifies the saved approval request.
        [Required]
        public Guid? ApprovalId { get; set; }

        // true = Approve; false = Reject.
        [Required]
        public bool? IsApproved { get; set; }
    }
}