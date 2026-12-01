using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;
using CustomerSupport.Mvc.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.Mvc.Controllers
{
    // View and form actions only: database access and AI inference remain in CustomerSupport.API.
    [Authorize]
    public sealed class AIConversationsController : Controller
    {
        private readonly IAIConversationsApi _conversations;

        public AIConversationsController(IAIConversationsApi conversations)
        {
            _conversations = conversations;
        }

        [HttpGet("/ai/conversations")]
        public Task<IActionResult> Index(CancellationToken ct)
        {
            return ShowConversationAsync(null, ct);
        }

        [HttpGet("/ai/conversations/{id:guid}")]
        public Task<IActionResult> Details(Guid id, CancellationToken ct)
        {
            return ShowConversationAsync(id, ct);
        }

        private async Task<IActionResult> ShowConversationAsync(Guid? id, CancellationToken ct)
        {
            AIConversationsPage page = await BuildPageAsync(id, ct);
            return View("Index", page);
        }

        private async Task<AIConversationsPage> BuildPageAsync(Guid? id, CancellationToken ct)
        {
            var page = new AIConversationsPage();
            ApiResult<List<AIConversationSession>> sessions =
                await _conversations.ListAsync(ct);

            if (!sessions.Ok)
            {
                page.LoadError = sessions.Message;
                return page;
            }

            page.Conversations = sessions.Data ?? new List<AIConversationSession>();
            page.SelectedConversationId = id ?? page.Conversations.FirstOrDefault()?.ConversationId;

            if (!page.SelectedConversationId.HasValue)
            {
                return page;
            }

            AIConversationSession? selected = page.Conversations.FirstOrDefault(
                x => x.ConversationId == page.SelectedConversationId.Value);

            if (selected == null)
            {
                // Never show a different user's conversation when a GUID is unknown.
                page.SelectedConversationId = null;
                page.LoadError = "The conversation was not found or is no longer available.";
                return page;
            }

            page.SelectedTitle = selected.Title;
            ApiResult<List<AIConversationMessage>> messages =
                await _conversations.GetMessagesAsync(selected.ConversationId, ct);

            if (messages.Ok)
            {
                page.Messages = messages.Data ?? new List<AIConversationMessage>();
            }
            else
            {
                page.LoadError = messages.Message;
            }

            return page;
        }

        [HttpPost("/ai/conversations/create")]
        public async Task<IActionResult> Create(
            CreateAIConversationForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please use a shorter conversation title (150 characters maximum).";
                return RedirectToAction(nameof(Index));
            }

            ApiResult<AIConversationSession> result =
                await _conversations.CreateAsync(form.Title, ct);

            if (!result.Ok || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "New conversation created.";
            return RedirectToAction(nameof(Details), new { id = result.Data.ConversationId });
        }

        [HttpPost("/ai/conversations/{id:guid}/messages")]
        public async Task<IActionResult> Send(
            Guid id, SendAIConversationMessageForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                AIConversationsPage page = await BuildPageAsync(id, ct);
                page.DraftMessage = form.Message;
                ModelState.AddModelError(string.Empty,
                    "Enter a message containing between 2 and 4,000 characters.");
                return View("Index", page);
            }

            ApiResult<AIConversationReply> result =
                await _conversations.SendAsync(id, form.Message.Trim(), ct);

            if (!result.Ok)
            {
                AIConversationsPage page = await BuildPageAsync(id, ct);
                page.DraftMessage = form.Message;
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Index", page);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("/ai/conversations/{id:guid}/delete")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            ApiResult<bool> result = await _conversations.DeleteAsync(id, ct);
            TempData[result.Ok ? "Success" : "Error"] = result.Ok
                ? "Conversation and its saved messages deleted."
                : result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}
