using CustomerSupport.Application.DTOs.Tickets;
using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Mappings
{
    // Provides common methods for converting approval entities into DTOs.
    public static class AIToolApprovalMapper
    {
        // Convert the stored approval details into the existing
        // CreateTicketRequestDTO required by the TicketService.
        public static CreateTicketRequestDTO CreateTicketDTO(AIToolApproval a)
        {
            return new CreateTicketRequestDTO
            {
                ProductId = a.ProductId!.Value,
                CategoryId = a.CategoryId,
                Subject = a.Subject!,
                Description = a.Description!,
                PriorityId = a.PriorityId!.Value
            };
        }

        // Convert the approval entity into a response DTO
        // that can be returned to Angular or MVC applications.
        public static AIToolApprovalResponseDTO ToResponse(AIToolApproval a)
        {
            // Get the current approval status stored in the database.
            var status = a.Status;

            // If the approval is still Pending but its expiration time has passed,
            // display its status as Expired to the user.
            if (status == AIToolApprovalStatus.Pending && a.ExpiresAtUtc <= DateTime.UtcNow)
            {
                status = AIToolApprovalStatus.Expired;
            }

            // Map the approval details to the response DTO.
            return new AIToolApprovalResponseDTO
            {
                // Basic approval information.
                // Convert enum values into readable strings.
                ApprovalId = a.Id,
                Action = a.Action.ToString(),
                Status = status.ToString(),

                // Existing ticket ID; null for a new ticket proposal.
                TicketId = a.TicketId,

                // Product and category details.
                ProductId = a.ProductId,
                ProductName = a.ProductName,
                CategoryId = a.CategoryId,
                CategoryName = a.CategoryName,

                // Details required for creating a new support ticket.
                Subject = a.Subject,
                Description = a.Description,

                // Current and proposed priority of the support ticket.
                CurrentPriority = a.CurrentPriority,
                ProposedPriority = a.PriorityId?.ToString(),

                // Current assignee and proposed Support Executive.
                CurrentAssignee = a.CurrentAssignee,
                SupportExecutiveId = a.SupportExecutiveId,
                SupportExecutiveName = a.SupportExecutiveName,

                // Current and expected ticket status.
                CurrentStatus = a.CurrentStatus,
                ProposedStatus = a.ProposedStatus,

                // Reason provided for changing the ticket priority.
                Reason = a.Reason,

                // Approval creation, expiration and decision timestamps.
                CreatedAtUtc = a.CreatedAt,
                ExpiresAtUtc = a.ExpiresAtUtc,
                DecidedAtUtc = a.DecidedAtUtc,

                // Actual ticket details after successfully executing the approved operation.
                // These properties remain null until successful execution.
                ResultTicketId = a.ResultTicketId,
                ResultTicketNumber = a.ResultTicketNumber,
                ResultStatus = a.ResultStatus,
                ResultPriority = a.ResultPriority,
                ResultAssignedToUserId = a.ResultAssignedToUserId
            };
        }
    }
}