
using CustomerSupport.Application.Configurations;
using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Helpers;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace CustomerSupport.Application.Services
{
    // Processes natural language instructions using the AI model
    // and prepares ticket operations for human approval.
    public sealed class AITicketActionService : IAITicketActionService
    {
        // Provides the configured AI chat client.
        private readonly IAIChatClientProvider _provider;

        // Creates role-specific AI tools and enables tool calling.
        private readonly AITicketActionToolFactory _factory;

        // Provides access to the actual saved approval and failure message.
        private readonly IAITicketWriteTools _writeTools;

        // Provides common user and input validation methods.
        private readonly AIToolApprovalValidator _validator;

        // Contains AI configuration settings such as timeout and maximum output tokens.
        private readonly AISettings _settings;

        // Inject the required dependencies using Dependency Injection.
        public AITicketActionService(
            IAIChatClientProvider provider,
            AITicketActionToolFactory factory,
            IAITicketWriteTools writeTools,
            AIToolApprovalValidator validator,
            IOptions<AISettings> options)
        {
            _provider = provider;
            _factory = factory;
            _writeTools = writeTools;
            _validator = validator;

            // Retrieve the AI configuration settings.
            _settings = options.Value;
        }

        // Process the user's instruction and return the pending approval
        // details or a message explaining why a proposal could not be created.

        // AITicketActionRequestDTO request
        // Contains the natural language instruction entered by the user.

        // CancellationToken ct
        // Used to stop the operation if the HTTP request is cancelled.
        public async Task<AITicketActionResponseDTO> ProcessAsync(
            AITicketActionRequestDTO request, CancellationToken ct)
        {
            // Ensure the currently logged-in user exists,
            // has an active account and has a valid role.
            await _validator.GetCurrentUserAsync(ct);

            // Validate the user's message, remove unnecessary spaces,
            // and ensure it does not exceed 2000 characters.
            string message = _validator.RequiredText(request.Message, 2000, "message");

            // Retrieve the AI tool permitted for the authenticated user's role.
            // Customer: Create ticket.
            // Support Executive: Change ticket priority.
            // Administrator: Assign ticket.
            var tools = _factory.CreateTools();

            // Reject the request if no tool is available for the user's role.
            if (tools.Count == 0)
            {
                throw new BusinessRuleException("Action not permitted.");
            }

            // Retrieve the configured AI chat client from the provider
            // and enable automatic function invocation.
            IChatClient client = _factory.EnableToolCalling(_provider.GetClient());

            // Prepare the messages to be sent to the AI model.
            // Each request is independent, so no previous conversation
            // history is retrieved or stored.
            var prompt = new List<ChatMessage>
            {
                // System message: Defines the AI model's responsibilities,
                // restrictions and instructions for using the available tool.
                new(ChatRole.System, AITicketActionToolFactory.Instructions),

                // User message: Contains the natural language instruction.
                new(ChatRole.User, message)
            };

            // Configure the options for the AI request.
            var options = new ChatOptions
            {
                // Provide the role-specific tool to the AI model.
                Tools = tools,

                // Request that the AI model does not call multiple
                // tools in a single response.
                AllowMultipleToolCalls = false,

                // Limit the maximum number of output tokens
                // that the AI model can generate.
                MaxOutputTokens = _settings.MaxOutputTokens
            };

            // Create a cancellation token source linked to the HTTP request.
            // This allows cancellation when the HTTP request is cancelled
            // or when the configured AI timeout is reached.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);

            // Cancel the AI operation if it exceeds the configured timeout.
            timeout.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSeconds));

            // Send the system instructions, user message and available tool
            // to the AI model and wait for the complete response.
            //
            // If the AI model requests a tool, the Function Invocation
            // Middleware automatically executes the corresponding C# method.
            //
            // The tool creates only a pending approval request.
            // No actual support ticket is created or modified at this stage.
            ChatResponse response = await client.GetResponseAsync(
                prompt, options, timeout.Token);

            // Retrieve the actual approval details created and saved
            // by the tool during the current HTTP request.
            var approval = _writeTools.CreatedApproval;

            // Check whether an approval request was successfully created.
            if (approval is not null)
            {
                // Return the saved approval details to the client application.
                return new AITicketActionResponseDTO
                {
                    // Ask the user to review the proposed operation.
                    Message = "Review and approve or reject the proposed operation.",

                    // Indicates that human approval is required.
                    // The client can display the Approve and Reject buttons
                    // while the approval is pending and has not expired.
                    RequiresApproval = true,

                    // Contains the actual saved approval details.
                    Approval = approval
                };
            }
            else
            {
                // No approval request was successfully created.
                // This may happen because of missing information,
                // invalid arguments or a business rule violation.

                // First, use the validation or business rule error message
                // returned by the tool, if available.
                //
                // Otherwise, use the AI-generated clarification message.
                // If both are unavailable, use a default message.
                string clarification = _writeTools.FailureMessage
                    ?? (string.IsNullOrWhiteSpace(response.Text)
                        ? "Provide a complete ticket action instruction."
                        : response.Text);

                // Return the reason why no approval request was created.
                return new AITicketActionResponseDTO
                {
                    // Display the failure or clarification message to the user.
                    Message = "No proposal was created. " + clarification,

                    // No proposal exists, so human approval is not required.
                    RequiresApproval = false,

                    // There are no saved approval details to return.
                    Approval = null
                };
            }
        }
    }
}