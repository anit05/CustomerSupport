using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Services
{
    // Implements the three AI tools used to prepare ticket operations.
    // These tools create pending approval requests without modifying actual tickets.
    public sealed class AITicketWriteTools : IAITicketWriteTools
    {
        // Service responsible for validating and saving pending approval requests.
        private readonly IAIToolApprovalService _approvalService;

        // Stores the actual approval response returned by the approval service.
        // Remains null if no approval request has been successfully created.
        public AIToolApprovalResponseDTO? CreatedApproval { get; private set; }

        // Stores the error message when a proposal cannot be created.
        // Used by AITicketActionService to return meaningful feedback to the user.
        public string? FailureMessage { get; private set; }

        // Indicates whether a proposal creation attempt has already been made
        // during the current HTTP request.
        private bool _attempted;

        // Inject the approval service using Dependency Injection.
        public AITicketWriteTools(IAIToolApprovalService approvalService)
        {
            _approvalService = approvalService;
        }

        // Common method used by all three AI proposal tools.
        // Validates and creates a pending approval without executing the actual operation.

        // AIToolAction action
        // Specifies the requested business operation.

        // AITicketActionInputDTO input
        // Contains the arguments supplied by the AI model.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        private async Task<object> ProposeAsync(
            AIToolAction action,
            AITicketActionInputDTO input,
            CancellationToken ct)
        {
            // The AI model may invoke a tool multiple times during a single request.
            // Allow only one proposal creation attempt per HTTP request.
            if (_attempted)
            {
                // If an approval has already been created successfully,
                // return the existing approval instead of creating a duplicate.
                if (CreatedApproval is not null)
                {
                    return CreatedApproval;
                }

                // If the previous attempt failed, ask the user to submit
                // a new request with the corrected information.
                return new
                {
                    status = "Invalid",
                    message = "Submit a new request."
                };
            }

            // Mark that a proposal creation attempt has started.
            // This prevents further attempts within the same HTTP request.
            _attempted = true;

            try
            {
                // Call the approval service to validate the supplied arguments
                // and save a pending approval request in the database.
                CreatedApproval = await _approvalService.CreateAsync(action, input, ct);

                // Return the actual saved approval details to the AI model.
                return CreatedApproval;
            }
            catch (ApplicationValidationException ex)
            {
                // Combine all validation errors into a single message
                // that can be returned to the client application.
                FailureMessage = string.Join(" ", ex.Errors);

                // Return the validation errors to the AI model
                // so it can understand why the proposal was not created.
                return new
                {
                    status = "Invalid",
                    errors = ex.Errors
                };
            }
            catch (BusinessRuleException ex)
            {
                // Store the reason why the requested operation is not allowed.
                FailureMessage = ex.Message;

                // Inform the AI model that a business rule has been violated.
                return new
                {
                    status = "Denied",
                    message = ex.Message
                };
            }
            catch (NotFoundException)
            {
                // Use a common error message when a requested resource
                // does not exist or is not accessible to the current user.
                FailureMessage = "Resource unavailable.";

                // Avoid revealing information about inaccessible resources.
                return new
                {
                    status = "NotFound",
                    message = "Resource unavailable."
                };
            }
            catch (ConflictException)
            {
                // A conflict may occur if the ticket has changed
                // while the approval proposal is being prepared.
                FailureMessage = "Request again.";

                // Inform the AI model that a fresh request is required.
                return new
                {
                    status = "Conflict",
                    message = "Request again."
                };
            }
        }

        // TOOL 1: Prepare a proposal for creating a new support ticket.
        // This tool is available only to Customers.

        // The AI model supplies the product name, subject, description,
        // priority and optional category extracted from the user's instruction.
        public Task<object> RequestCreateTicketAsync(
            string productName,
            string subject,
            string description,
            string priority,
            string? category = null,
            CancellationToken ct = default)
        {
            // Convert the individual AI-generated tool arguments
            // into our common AITicketActionInputDTO.
            var input = new AITicketActionInputDTO
            {
                ProductName = productName,
                Subject = subject,
                Description = description,
                Priority = priority,
                CategoryName = category
            };

            // Call the common proposal method to create a pending approval
            // for ticket creation. No actual support ticket is created.
            return ProposeAsync(AIToolAction.CreateTicket, input, ct);
        }

        // TOOL 2: Prepare a proposal for changing an existing ticket's priority.
        // This tool is available only to Support Executives.

        // The AI model supplies the ticket ID, requested new priority
        // and reason for changing the priority.
        public Task<object> RequestChangeTicketPriorityAsync(
            int ticketId,
            string newPriority,
            string reason,
            CancellationToken ct = default)
        {
            // Map the AI-generated arguments to the common input DTO.
            var input = new AITicketActionInputDTO
            {
                TicketId = ticketId,
                Priority = newPriority,
                Reason = reason
            };

            // Create a pending approval for changing the ticket priority.
            // The existing ticket priority remains unchanged.
            return ProposeAsync(AIToolAction.ChangePriority, input, ct);
        }

        // TOOL 3: Prepare a proposal for assigning an existing support ticket.
        // This tool is available only to Administrators.

        // The AI model supplies the ticket ID and the Support Executive's
        // name or email rather than generating a database user ID.
        public Task<object> RequestAssignTicketAsync(
            int ticketId,
            string supportExecutiveName,
            CancellationToken ct = default)
        {
            // Map the AI-generated arguments to the common input DTO.
            var input = new AITicketActionInputDTO
            {
                TicketId = ticketId,
                SupportExecutiveName = supportExecutiveName
            };

            // Create a pending approval for ticket assignment.
            // The actual ticket assignment remains unchanged.
            return ProposeAsync(AIToolAction.AssignTicket, input, ct);
        }
    }
}