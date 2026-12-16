using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.Mvc.Controllers
{
    // MVC only manages the UI. The Web API owns the job queue and AI processing.
    [Authorize(Roles = "Administrator")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class AIReportJobsController : Controller
    {
        private const int PageSize = 20;
        private readonly IAIReportJobsApi _api;

        public AIReportJobsController(IAIReportJobsApi api)
        {
            _api = api;
        }

        [HttpGet("/ai/jobs")]
        public async Task<IActionResult> Index(int? ticketId, int pageNumber = 1, CancellationToken ct = default)
        {
            return View(await BuildPageAsync(ticketId, pageNumber, ct));
        }

        [HttpPost("/ai/jobs")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(AIReportJobForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", await BuildPageAsync(form.TicketId, 1, ct));
            }

            var result = await _api.SubmitAsync(form.TicketId, ct);
            if (!result.Ok || result.Data is null || result.Data.JobId == Guid.Empty)
            {
                // Never automatically retry a submission: the API may already have saved it.
                TempData["Error"] = result.Message + " Check your job history before submitting again.";
                return RedirectToAction(nameof(Index), new { ticketId = form.TicketId });
            }

            // Redirect after POST so refreshing cannot create a duplicate job.
            TempData["Success"] = "Report request accepted. You can leave this page while processing continues.";
            return RedirectToAction(nameof(Details), new { id = result.Data.JobId });
        }

        [HttpGet("/ai/jobs/{id:guid}")]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        {
            var result = await _api.GetAsync(id, ct);
            return View(new AIReportJobDetailsPage
            {
                JobId = id,
                Job = result.Ok ? result.Data : null,
                LoadError = result.Ok && result.Data is not null ? null : result.Message
            });
        }

        // Read-only status endpoint used by the browser's polling script.
        // The API still validates ownership on every request.
        [HttpGet("/ai/jobs/{id:guid}/panel")]
        public async Task<IActionResult> Panel(Guid id, CancellationToken ct)
        {
            var result = await _api.GetAsync(id, ct);
            if (!result.Ok || result.Data is null)
            {
                return StatusCode(result.StatusCode >= 400 ? result.StatusCode : 502);
            }
            return PartialView("_JobPanel", result.Data);
        }

        [HttpPost("/ai/jobs/{id:guid}/cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        {
            var result = await _api.CancelAsync(id, ct);
            if (!result.Ok || result.Data is null)
            {
                TempData["Error"] = result.Message + " Review the latest status before trying again.";
            }
            else if (result.Data.Status == "Cancelled")
            {
                TempData["Success"] = "Job cancelled. No report will be published for this job.";
            }
            else if (result.Data.Status is "Completed" or "Failed")
            {
                TempData["Success"] = $"The job is already {result.Data.Status.ToLowerInvariant()}. Its status was not changed.";
            }
            else
            {
                TempData["Error"] = "Cancellation was not confirmed. Check the latest job status.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<AIReportJobsPage> BuildPageAsync(int? ticketId, int pageNumber, CancellationToken ct)
        {
            // Keep the pagination offset within the API's integer range.
            pageNumber = Math.Clamp(pageNumber, 1, int.MaxValue / PageSize);
            var result = await _api.GetAllAsync(pageNumber, PageSize, ct);
            return new AIReportJobsPage
            {
                TicketId = ticketId is > 0 ? ticketId : null,
                PageNumber = pageNumber,
                PageSize = PageSize,
                Jobs = result.Ok ? result.Data ?? [] : [],
                LoadError = result.Ok && result.Data is not null ? null : result.Message
            };
        }
    }
}
