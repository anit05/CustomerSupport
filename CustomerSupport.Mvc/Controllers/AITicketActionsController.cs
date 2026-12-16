using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;
using CustomerSupport.Mvc.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.Mvc.Controllers
{
    // The MVC controller handles the UI only. All AI and approval rules remain in Web API.
    [Authorize(Roles = "Customer,SupportExecutive,Administrator")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class AITicketActionsController : Controller
    {
        private readonly IAITicketActionsApi _api;

        public AITicketActionsController(IAITicketActionsApi api)
        {
            _api = api;
        }

        [HttpGet("/ai/ticket-actions")]
        public async Task<IActionResult> Index(Guid? approvalId, int? ticketId, CancellationToken ct)
        {
            var page = await BuildPageAsync(approvalId, ct);

            // Optional shortcut from an existing ticket screen. This only fills the text box.
            if (ticketId is > 0 && !approvalId.HasValue)
            {
                if (User.IsInRole("SupportExecutive"))
                {
                    page.Message = $"Change the priority of ticket {ticketId} to High because ";
                }
                else if (User.IsInRole("Administrator"))
                {
                    page.Message = $"Assign ticket {ticketId} to ";
                }
            }

            return View(page);
        }

        [HttpPost("/ai/ticket-actions")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(AITicketActionForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                var invalidPage = await BuildPageAsync(null, ct);
                invalidPage.Message = form.Message;
                return View("Index", invalidPage);
            }

            // The API derives the user's role and identity from the JWT.
            var result = await _api.ProcessAsync(form.Message.Trim(), ct);

            if (!result.Ok || result.Data is null)
            {
                // A timeout can occur after the API saved a proposal. Never retry automatically.
                TempData["Error"] = result.Message +
                    " Check your approval history before submitting another instruction.";
                return RedirectToAction(nameof(Index));
            }

            var reply = result.Data;
            if (reply.Approval is { ApprovalId: var id } && id != Guid.Empty)
            {
                // Redirect to a GET page, so refreshing cannot submit the AI request again.
                // The review page retrieves the authoritative saved proposal from the API.
                return RedirectToAction(nameof(Index), new { approvalId = id });
            }

            // No approval exists: show the clarification and let the user complete the instruction.
            var page = await BuildPageAsync(null, ct);
            page.Message = form.Message;
            page.Feedback = string.IsNullOrWhiteSpace(reply.Message)
                ? "No proposal was created. Enter a complete instruction."
                : reply.Message;
            return View("Index", page);
        }

        [HttpPost("/ai/ticket-actions/decision")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decide(AITicketActionDecisionForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid || form.ApprovalId is not Guid id || id == Guid.Empty ||
                form.IsApproved is not bool isApproved)
            {
                TempData["Error"] = "A valid approval ID and decision are required.";
                return RedirectToAction(nameof(Index));
            }

            // Only the explicit decision is sent; proposed ticket values cannot be edited here.
            var result = await _api.DecideAsync(id, isApproved, ct);
            if (!result.Ok || result.Data is null)
            {
                TempData["Error"] = result.Message +
                    " Refresh the approval details before trying again.";
                return RedirectToAction(nameof(Index), new { approvalId = id });
            }

            // HTTP 200 alone does not mean the business operation executed.
            // An already-decided proposal may return its previous final status.
            switch (result.Data.Status)
            {
                case "Executed":
                    TempData["Success"] = "The approval has been executed successfully.";
                    break;
                case "Rejected":
                    TempData["Success"] = "The proposal is rejected. No operation was executed for this proposal.";
                    break;
                case "Expired":
                    TempData["Error"] = "The proposal has expired. Submit a new instruction.";
                    break;
                default:
                    TempData["Error"] = "The decision is not confirmed. Review the current approval status.";
                    break;
            }

            return RedirectToAction(nameof(Index), new { approvalId = id });
        }

        private async Task<AITicketActionsPage> BuildPageAsync(Guid? approvalId, CancellationToken ct)
        {
            var page = new AITicketActionsPage();
            var result = await _api.GetApprovalsAsync(ct);
            if (!result.Ok)
            {
                page.LoadError = result.Message;
                return page;
            }

            page.Approvals = result.Data ?? [];
            if (approvalId.HasValue)
            {
                // Only select an approval returned for this authenticated user.
                page.SelectedApproval = page.Approvals.FirstOrDefault(x => x.ApprovalId == approvalId.Value);
                if (page.SelectedApproval is null)
                {
                    page.LoadError = "The approval was not found in your recent approval history.";
                }
            }

            return page;
        }
    }
}
