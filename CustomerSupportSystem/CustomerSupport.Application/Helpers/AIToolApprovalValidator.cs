using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.CurrentUser;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Helpers
{
    // Provides common validation methods for all three approval scenarios.
    public sealed class AIToolApprovalValidator
    {
        // Used to retrieve user information from the database.
        private readonly IUserRepository _users;

        // Used to retrieve support ticket information from the database.
        private readonly ITicketRepository _tickets;

        // Provides the authenticated user's ID and role from JWT claims.
        private readonly ICurrentUserService _currentUser;

        // Inject the required dependencies using Dependency Injection.
        public AIToolApprovalValidator(
            IUserRepository users,
            ITicketRepository tickets,
            ICurrentUserService currentUser)
        {
            _users = users;
            _tickets = tickets;
            _currentUser = currentUser;
        }

        // Retrieve and validate the currently logged-in user.
        public async Task<User> GetCurrentUserAsync(CancellationToken ct)
        {
            // Ensure the user is authenticated and has a valid user ID.
            // Never use a user ID supplied by the AI model.
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not int userId)
            {
                throw new BusinessRuleException("Please sign in.");
            }

            // Stop processing if the request has been cancelled.
            ct.ThrowIfCancellationRequested();

            // Retrieve the latest user information from the database.
            var user = await _users.GetByIdAsync(userId);

            // Ensure the user exists, the account is active,
            // and the database role matches the role in the JWT token.
            if (user is null || !user.IsActive || user.RoleId != _currentUser.Role)
            {
                throw new BusinessRuleException("Invalid account or role.");
            }

            // Return the successfully validated user.
            return user;
        }

        // Check whether the user's role is allowed to perform
        // the requested business operation.
        public void CheckRole(AIToolAction action, RoleType role)
        {
            // Determine whether the requested action is allowed
            // based on the authenticated user's role.
            bool allowed = action switch
            {
                // Only Customers can request ticket creation.
                AIToolAction.CreateTicket =>
                    role == RoleType.Customer,

                // Only Support Executives can request priority changes.
                AIToolAction.ChangePriority =>
                    role == RoleType.SupportExecutive,

                // Only Administrators can request ticket assignments.
                AIToolAction.AssignTicket =>
                    role == RoleType.Administrator,

                // Deny any unknown or unsupported operation.
                _ => false
            };

            // Reject the request if the user does not have permission.
            if (!allowed)
            {
                throw new BusinessRuleException("Action not permitted.");
            }
        }

        // Retrieve an existing support ticket and validate user access.
        public async Task<SupportTicket> GetTicketAsync(
            int id,
            User user,
            CancellationToken ct)
        {
            // Stop processing if the request has been cancelled.
            ct.ThrowIfCancellationRequested();

            // Retrieve the ticket without EF Core change tracking,
            // because we only need its information for validation.
            var ticket = await _tickets.GetByIdAsync(id, trackChanges: false);

            // Reject the request if the ticket does not exist or
            // if the Support Executive is trying to access a ticket
            // that is not assigned to them.
            if (ticket is null ||
                (user.RoleId == RoleType.SupportExecutive &&
                 ticket.AssignedToUserId != user.Id))
            {
                // Use a common error message to avoid revealing
                // information about inaccessible tickets.
                throw new NotFoundException("Ticket not found or inaccessible.");
            }

            // Return the successfully validated ticket.
            return ticket;
        }

        // Validate a required text value and its maximum allowed length.
        public string RequiredText(string? value, int max, string field)
        {
            // Remove leading and trailing spaces.
            // Convert a null value into an empty string.
            string text = value?.Trim() ?? string.Empty;

            // Reject the value if it is empty or exceeds
            // the maximum allowed number of characters.
            if (text.Length == 0 || text.Length > max)
            {
                // Include the field name and maximum length
                // in the validation error message.
                throw new ApplicationValidationException(
                    [$"Provide a valid {field} " +
                     $"(maximum {max} characters)."]);
            }

            // Return the cleaned and validated text.
            return text;
        }

        // Validate and convert a priority name into TicketPriorityType.
        public TicketPriorityType ParsePriority(string? value)
        {
            // Ensure the priority name is not empty and does not exceed 50 characters.
            string name = RequiredText(value, 50, "priority");

            // Check whether the supplied value matches an existing
            // priority enum name, ignoring uppercase and lowercase differences.
            if (!Enum.GetNames<TicketPriorityType>()
                .Any(x => x.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException(
                    ["Choose Low, Medium, High or Critical."]);
            }

            // Convert the validated priority name into its enum value.
            // For example, "High" or "high" becomes TicketPriorityType.High.
            return Enum.Parse<TicketPriorityType>(name, ignoreCase: true);
        }
    }
}