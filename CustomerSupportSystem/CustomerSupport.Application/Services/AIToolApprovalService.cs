
using CustomerSupport.Application.DTOs.Tickets;
using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Helpers;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Application.Mappings;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Services
{
    // Manages the complete human approval workflow for AI-requested ticket operations.
    public sealed class AIToolApprovalService : IAIToolApprovalService
    {
        // Used to store and retrieve approval requests from the database.
        private readonly IAIToolApprovalRepository _repository;

        // Existing service used to execute actual ticket operations.
        private readonly ITicketService _ticketService;

        // Ensures the ticket operation and approval update are saved together.
        private readonly IDatabaseTransactionService _transaction;

        // Provides common user, role and input validation methods.
        private readonly AIToolApprovalValidator _validator;

        // Prepares the approval details for all three ticket operations.
        private readonly AIToolApprovalPreparationHelper _preparation;

        // Inject the required dependencies using Dependency Injection.
        public AIToolApprovalService(
            IAIToolApprovalRepository repository,
            ITicketService ticketService,
            IDatabaseTransactionService transaction,
            AIToolApprovalValidator validator,
            AIToolApprovalPreparationHelper preparation)
        {
            _repository = repository;
            _ticketService = ticketService;
            _transaction = transaction;
            _validator = validator;
            _preparation = preparation;
        }

        // Create a pending approval request for an AI-requested operation.
        // No actual ticket operation is executed at this stage.

        // AIToolAction action
        // Specifies the requested business operation.

        // AITicketActionInputDTO input
        // Contains the arguments supplied by the AI model.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        public async Task<AIToolApprovalResponseDTO> CreateAsync(
            AIToolAction action,
            AITicketActionInputDTO input,
            CancellationToken ct)
        {
            // Retrieve and validate the currently logged-in user.
            var user = await _validator.GetCurrentUserAsync(ct);

            // Ensure the user's role is allowed to perform the requested operation.
            _validator.CheckRole(action, user.RoleId);

            // Create a new approval entity with an initial Pending status.
            var approval = new AIToolApproval
            {
                // Generate a unique ID for the approval request.
                Id = Guid.NewGuid(),

                // Associate the approval with the authenticated user.
                UserId = user.Id,

                // Store the requested business operation.
                Action = action,

                // Record who created the approval request.
                CreatedBy = user.Id,

                // The operation is waiting for human approval.
                Status = AIToolApprovalStatus.Pending
            };

            // Prepare the approval details based on the requested operation.
            switch (action)
            {
                case AIToolAction.CreateTicket:
                    // Prepare the information required to create a new ticket.
                    await _preparation.PrepareCreateAsync(approval, input, ct);
                    break;

                case AIToolAction.ChangePriority:
                    // Prepare the information required to change ticket priority.
                    await _preparation.PreparePriorityAsync(approval, input, user, ct);
                    break;

                case AIToolAction.AssignTicket:
                    // Prepare the information required to assign a ticket.
                    await _preparation.PrepareAssignmentAsync(approval, input, user, ct);
                    break;
            }

            // Populate the readable display values required by the approval screen.
            await _preparation.PopulateDisplayNamesAsync(approval, user, ct);

            // Set the approval validity period to 10 minutes.
            // The user must approve the proposal before this time.
            approval.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);

            // Add only the approval entity to the DbContext.
            // The actual support ticket remains unchanged.
            await _repository.AddAsync(approval, ct);

            // Save the pending approval request in SQL Server.
            await _repository.SaveChangesAsync(ct);

            // Convert the saved approval entity into a response DTO.
            // The client application can display the approval details.
            return AIToolApprovalMapper.ToResponse(approval);
        }

        // Retrieve recent approval requests belonging to the currently logged-in user.
        public async Task<IReadOnlyList<AIToolApprovalResponseDTO>> ListAsync(CancellationToken ct)
        {
            // Retrieve and validate the authenticated user.
            var user = await _validator.GetCurrentUserAsync(ct);

            // Retrieve only the approval records belonging to this user.
            var approvals = await _repository.GetAllForUserAsync(user.Id, ct);

            // Convert each approval entity into a response DTO
            // and return the approval history to the client.
            return approvals.Select(AIToolApprovalMapper.ToResponse).ToList();
        }

        // Process the user's decision to approve or reject a proposed operation.
        // AIToolApprovalDecisionRequestDTO request
        // Contains the approval ID and the user's decision.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        public Task<AIToolApprovalResponseDTO> DecideAsync(
            AIToolApprovalDecisionRequestDTO request,
            CancellationToken ct)
        {
            // Ensure a valid approval ID and an explicit decision are provided.
            // IsApproved = true means Approve.
            // IsApproved = false means Reject.
            if (request.ApprovalId is not Guid id || id == Guid.Empty ||
                request.IsApproved is not bool isApproved)
            {
                throw new ApplicationValidationException(
                    ["Approval ID and decision are required."]);
            }

            // Execute the decision processing inside a database transaction.
            // This ensures the ticket operation and approval status update
            // are either committed together or rolled back together.
            return _transaction.ExecuteAsync(
                () => ProcessDecisionAsync(id, isApproved, ct),
                ct);
        }

        // Process the human decision using the previously saved approval details.

        // Guid id
        // Unique ID of the approval request.

        // bool isApproved
        // Indicates whether the user approved or rejected the proposal.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        private async Task<AIToolApprovalResponseDTO> ProcessDecisionAsync(
            Guid id,
            bool isApproved,
            CancellationToken ct)
        {
            // Retrieve and validate the currently logged-in user.
            var user = await _validator.GetCurrentUserAsync(ct);

            // Retrieve the approval using both the approval ID and user ID.
            // This prevents users from approving or rejecting another user's request.
            var approval = await _repository.GetOwnedAsync(id, user.Id, ct);

            // Reject the request if the approval does not exist
            // or does not belong to the current user.
            if (approval is null)
            {
                throw new NotFoundException("Approval not found.");
            }

            // Verify that the user's current role still permits the operation.
            _validator.CheckRole(approval.Action, user.RoleId);

            // Only Pending approvals can be processed.
            // If the request has already been executed, rejected or expired,
            // return its existing details without executing it again.
            if (approval.Status != AIToolApprovalStatus.Pending)
            {
                return AIToolApprovalMapper.ToResponse(approval);
            }

            // Check whether the approval validity period has ended.
            if (approval.ExpiresAtUtc <= DateTime.UtcNow)
            {
                // Mark the approval as Expired.
                // No actual ticket operation will be executed.
                approval.Status = AIToolApprovalStatus.Expired;
            }
            else if (!isApproved)
            {
                // The user has rejected the proposed operation.
                // Update only the approval record without modifying the ticket.
                approval.Status = AIToolApprovalStatus.Rejected;

                // Record who rejected the proposal and when.
                approval.DecidedByUserId = user.Id;
                approval.DecidedAtUtc = DateTime.UtcNow;
            }
            else
            {
                // Ensure the approval has not expired before execution.
                if (approval.ExpiresAtUtc <= DateTime.UtcNow)
                {
                    throw new ConflictException("Review changed or expired. Request again.");
                }

                // Stop processing if the request has been cancelled.
                ct.ThrowIfCancellationRequested();

                // Execute the actual business operation using the stored approval details
                var ticket = await ExecuteAsync(approval);

                // Store the actual ticket details returned by the TicketService.
                approval.ResultTicketId = ticket.Id;
                approval.ResultTicketNumber = ticket.TicketNumber;
                approval.ResultStatus = ticket.StatusName;
                approval.ResultPriority = ticket.PriorityName;
                approval.ResultAssignedToUserId = ticket.AssignedToUserId;

                // Mark the approval as Executed only after successful execution.
                approval.Status = AIToolApprovalStatus.Executed;

                // Record who approved the operation and when.
                approval.DecidedByUserId = user.Id;
                approval.DecidedAtUtc = DateTime.UtcNow;
            }

            // Update the audit information for the approval record.
            approval.UpdatedAt = DateTime.UtcNow;
            approval.UpdatedBy = user.Id;

            // Save the updated approval status, decision and execution details.
            // These changes participate in the same database transaction
            // as the actual ticket operation.
            await _repository.SaveChangesAsync(ct);

            // Return the final approval status and execution result.
            return AIToolApprovalMapper.ToResponse(approval);
        }

        // Execute the approved business operation using the existing TicketService.
        // This method is called only after receiving human approval.

        // AIToolApproval a
        // Contains the previously saved details of the approved operation.
        private async Task<TicketDetailsResponseDTO> ExecuteAsync(AIToolApproval a)
        {
            // Determine which business operation needs to be executed.
            switch (a.Action)
            {
                case AIToolAction.CreateTicket:
                    // Convert the stored approval details into the existing
                    // CreateTicketRequestDTO and create a new support ticket.
                    return await _ticketService.CreateAsync(
                        AIToolApprovalMapper.CreateTicketDTO(a));

                case AIToolAction.ChangePriority:
                    // Update the priority of the existing support ticket.
                    return await _ticketService.UpdateClassificationAsync(
                        a.TicketId!.Value,
                        new UpdateTicketClassificationRequestDTO
                        {
                            // Preserve the existing ticket category.
                            CategoryId = a.CategoryId,

                            // Apply the approved new priority.
                            PriorityId = a.PriorityId!.Value
                        });

                case AIToolAction.AssignTicket:
                    // Assign the existing ticket to the approved Support Executive.
                    return await _ticketService.AssignAsync(
                        a.TicketId!.Value,
                        new AssignTicketRequestDTO
                        {
                            // Use the previously validated Support Executive ID.
                            SupportExecutiveId = a.SupportExecutiveId!.Value
                        });

                default:
                    // Reject any unknown or unsupported business operation.
                    throw new BusinessRuleException("Unknown action.");
            }
        }
    }
}