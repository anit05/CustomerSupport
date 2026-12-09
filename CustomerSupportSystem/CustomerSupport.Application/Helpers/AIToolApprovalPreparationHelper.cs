using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Helpers
{
    // Prepares and validates proposals for all three AI ticket operations.
    // This class does not create or modify actual support tickets.
    public sealed class AIToolApprovalPreparationHelper
    {
        // Repositories used to retrieve existing database information.
        private readonly IUserRepository _users;
        private readonly IProductRepository _products;
        private readonly ITicketCategoryRepository _categories;
        private readonly ITicketPriorityRepository _priorities;

        // Provides common validation methods.
        private readonly AIToolApprovalValidator _validator;

        // Inject the required dependencies using Dependency Injection.
        public AIToolApprovalPreparationHelper(
            IUserRepository users,
            IProductRepository products,
            ITicketCategoryRepository categories,
            ITicketPriorityRepository priorities,
            AIToolApprovalValidator validator)
        {
            _users = users;
            _products = products;
            _categories = categories;
            _priorities = priorities;
            _validator = validator;
        }

        // Scenario 1: Prepare an approval request for creating a new ticket.
        // AIToolApproval approval
        // Approval entity that will store the validated ticket details.

        // AITicketActionInputDTO input
        // Contains the ticket details extracted by the AI model,
        // such as product name, subject, description, category and priority.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        public async Task PrepareCreateAsync(
            AIToolApproval approval,
            AITicketActionInputDTO input,
            CancellationToken ct)
        {
            // Stop processing if the request has been cancelled.
            ct.ThrowIfCancellationRequested();

            // Validate the product name supplied by the AI model.
            string productName = _validator.RequiredText(input.ProductName, 200, "product");

            // Search for active products matching the supplied product name.
            // Ignore uppercase and lowercase differences.
            // Two matches are sufficient to identify an ambiguous product name.
            var products = (await _products.GetAllAsync(activeOnly: true))
                .Where(x => x.Name.Equals(productName, StringComparison.OrdinalIgnoreCase))
                .Take(2)
                .ToList();

            // Exactly one matching product must exist.
            // Zero matches means the product was not found.
            // Multiple matches mean the product name is ambiguous.
            if (products.Count != 1)
            {
                throw new BusinessRuleException("Specify one exact active product.");
            }

            // Store the actual product ID retrieved from the database.
            approval.ProductId = products[0].Id;

            // Validate and store the ticket subject and description.
            approval.Subject = _validator.RequiredText(input.Subject, 200, "subject");
            approval.Description = _validator.RequiredText(input.Description, 5000, "description");

            // Convert the supplied priority name into its enum value.
            approval.PriorityId = _validator.ParsePriority(input.Priority);

            // Ticket category is optional.
            // Validate it only when a category name is supplied.
            if (!string.IsNullOrWhiteSpace(input.CategoryName))
            {
                string name = _validator.RequiredText(input.CategoryName, 150, "category");

                // Search for active categories matching the supplied name.
                var categories =
                    (await _categories.GetAllAsync(activeOnly: true))
                    .Where(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    .Take(2)
                    .ToList();

                // Ensure exactly one matching active category exists.
                if (categories.Count != 1)
                {
                    throw new BusinessRuleException("Specify one exact active category.");
                }

                // Store the actual category ID retrieved from the database.
                approval.CategoryId = categories[0].Id;
            }
        }

        // Scenario 2: Prepare an approval request for changing ticket priority.
        // AIToolApproval approval
        // Approval entity that will store the validated priority change details.

        // AITicketActionInputDTO input
        // Contains the ticket ID, requested new priority,
        // and reason for changing the priority extracted by the AI model.

        // User user
        // Represents the currently logged-in user.
        // Used to verify whether the ticket is assigned to this Support Executive.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        public async Task PreparePriorityAsync(
            AIToolApproval approval,
            AITicketActionInputDTO input,
            User user,
            CancellationToken ct)
        {
            // Retrieve the ticket and verify that the user can access it.
            var ticket = await _validator.GetTicketAsync(input.TicketId, user, ct);

            // Store the ID of the ticket whose priority will be changed.
            approval.TicketId = ticket.Id;

            // Preserve the existing category because the user
            // requested only a priority change.
            approval.CategoryId = ticket.CategoryId;

            // Validate and store the requested new priority.
            approval.PriorityId = _validator.ParsePriority(input.Priority);

            // Validate and store the reason for changing the priority.
            approval.Reason = _validator.RequiredText(input.Reason, 500, "reason");

            // Store a copy of the ticket's current RowVersion.
            // This helps detect whether the ticket has been modified
            // after the approval request was prepared.
            approval.ExpectedTicketVersion = ticket.RowVersion.ToArray();
        }

        // Scenario 3: Prepare an approval request for assigning a ticket.
        // AIToolApproval approval
        // Approval entity that will store the validated ticket assignment details.

        // AITicketActionInputDTO input
        // Contains the ticket ID and the Support Executive's name or email
        // extracted from the user's instruction by the AI model.

        // User user
        // Represents the currently logged-in Administrator.
        // Used to validate access to the requested support ticket.

        // CancellationToken ct
        // Used to stop the operation if the request is cancelled.
        public async Task PrepareAssignmentAsync(
            AIToolApproval approval,
            AITicketActionInputDTO input,
            User user,
            CancellationToken ct)
        {
            // Retrieve the existing ticket and validate user access.
            var ticket = await _validator.GetTicketAsync(input.TicketId, user, ct);

            // Validate the Support Executive's name or email supplied by the AI model.
            string name = _validator.RequiredText(
                input.SupportExecutiveName,
                256,
                "support executive name or email");

            // Search for active Support Executives matching the supplied value.
            var matches = await _users.FindSupportExecutivesAsync(name, ct);

            // Ensure exactly one Support Executive is identified.
            // Otherwise, ask the user to provide a more specific name or email.
            if (matches.Count != 1)
            {
                throw new BusinessRuleException("Provide one executive's full name or email.");
            }

            // Store the actual ticket ID and Support Executive ID.
            approval.TicketId = ticket.Id;
            approval.SupportExecutiveId = matches[0].Id;

            // Store the current ticket version to detect future changes.
            approval.ExpectedTicketVersion = ticket.RowVersion.ToArray();
        }

        // Populate the display values required by the approval screen.
        // These values are retrieved from the database instead of
        // directly trusting the names supplied by the AI model.
        public async Task PopulateDisplayNamesAsync(
            AIToolApproval approval,
            User user,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            // Retrieve the product name using the stored product ID.
            // Applicable when creating a new support ticket.
            if (approval.ProductId.HasValue)
            {
                var product = await _products.GetByIdAsync(approval.ProductId.Value, trackChanges: false);

                approval.ProductName = product?.Name;
            }

            // Retrieve the category name using the stored category ID.
            // Applicable when creating a ticket or changing its priority.
            if (approval.CategoryId.HasValue)
            {
                var category = await _categories.GetByIdAsync(approval.CategoryId.Value, trackChanges: false);

                approval.CategoryName = category?.Name;
            }

            // Ticket creation does not require an existing support ticket.
            if (!approval.TicketId.HasValue)
            {
                return;
            }

            // Retrieve the existing ticket and validate user access.
            var ticket = await _validator.GetTicketAsync(approval.TicketId.Value, user, ct);

            // Ensure the ticket has not changed since preparing the proposal.
            if (approval.ExpectedTicketVersion is null ||
                !approval.ExpectedTicketVersion.SequenceEqual(ticket.RowVersion))
            {
                throw new ConflictException("Ticket changed. Create a new proposal.");
            }

            // Scenario 2: Populate the current ticket priority.
            if (approval.Action == AIToolAction.ChangePriority)
            {
                // Convert the existing priority enum into a readable name.
                // For example, Medium or High.
                approval.CurrentPriority = ticket.PriorityId.ToString();
            }

            // Scenario 3: Populate the ticket assignment details.
            if (approval.Action == AIToolAction.AssignTicket)
            {
                // Retrieve the name of the currently assigned Support Executive.
                if (ticket.AssignedToUserId.HasValue)
                {
                    var currentExecutive = await _users.GetByIdAsync(ticket.AssignedToUserId.Value);

                    approval.CurrentAssignee = currentExecutive is not null
                        ? $"{currentExecutive.FirstName} {currentExecutive.LastName}"
                        : $"User ID {ticket.AssignedToUserId.Value}";
                }
                else
                {
                    // The ticket is not currently assigned to anyone.
                    approval.CurrentAssignee = "Unassigned";
                }

                // Retrieve the name of the proposed Support Executive.
                if (approval.SupportExecutiveId.HasValue)
                {
                    var executive = await _users.GetByIdAsync(approval.SupportExecutiveId.Value);

                    if (executive is not null)
                    {
                        approval.SupportExecutiveName = $"{executive.FirstName} {executive.LastName}";
                    }
                }

                // Store the existing ticket status.
                approval.CurrentStatus = ticket.StatusId.ToString();

                // An Open ticket becomes Assigned after successful assignment.
                // Otherwise, preserve the existing ticket status.
                approval.ProposedStatus =
                    ticket.StatusId == TicketStatusType.Open
                        ? TicketStatusType.Assigned.ToString()
                        : ticket.StatusId.ToString();
            }
        }
    }
}