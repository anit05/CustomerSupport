
using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/ai/ticket-actions")]
    public sealed class AITicketActionsController : ControllerBase
    {
        // Service responsible for communicating with the AI model
        // and preparing pending approval requests.
        private readonly IAITicketActionService _ticketActionService;

        // Service responsible for retrieving approval requests
        // and processing human approval or rejection.
        private readonly IAIToolApprovalService _approvalService;

        // Inject both application services using Dependency Injection.
        public AITicketActionsController(
            IAITicketActionService ticketActionService,
            IAIToolApprovalService approvalService)
        {
            _ticketActionService = ticketActionService;
            _approvalService = approvalService;
        }

        // POST: api/ai/ticket-actions
        // Processes a natural language instruction using AI.
        // Creates a pending approval if the instruction is valid.
        // No actual ticket operation is executed at this stage.
        [HttpPost]
        public async Task<ActionResult<ApiResponse<AITicketActionResponseDTO>>> Process(
                [FromBody] AITicketActionRequestDTO request,
                CancellationToken ct)
        {
            // Send the instruction to the AI ticket action service.
            var result = await _ticketActionService.ProcessAsync(request, ct);

            // Return the AI message and approval details, if available.
            return Ok(ApiResponse<AITicketActionResponseDTO>
                .SuccessResponse(result, "AI request processed successfully."));
        }

        // GET: api/ai/ticket-actions/approvals
        // Retrieves approval requests belonging to the currently authenticated user.
        [HttpGet("approvals")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<AIToolApprovalResponseDTO>>>> GetApprovals(
            CancellationToken ct)
        {
            // Retrieve the current user's approval requests.
            var result = await _approvalService.ListAsync(ct);

            // Return the approval history to the client application.
            return Ok(ApiResponse<IReadOnlyList<AIToolApprovalResponseDTO>>
                .SuccessResponse(result));
        }

        // POST: api/ai/ticket-actions/decision
        // Processes the user's decision to approve or reject a proposal.
        [HttpPost("decision")]
        public async Task<ActionResult<ApiResponse<AIToolApprovalResponseDTO>>> Decide(
                [FromBody] AIToolApprovalDecisionRequestDTO request,
                CancellationToken ct)
        {
            // Validate the approval and process the human decision.
            // If approved, execute the operation after revalidation.
            // If rejected, update only the approval status.
            var result = await _approvalService.DecideAsync(
                request, ct);

            // Return the actual approval status and execution result.
            return Ok(ApiResponse<AIToolApprovalResponseDTO>
                .SuccessResponse(result, "Approval decision processed."));
        }
    }
}