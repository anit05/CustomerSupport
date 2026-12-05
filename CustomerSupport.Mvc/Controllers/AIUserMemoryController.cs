using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;
using CustomerSupport.Mvc.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.Mvc.Controllers
{
    [Authorize]
    public sealed class AIUserMemoryController : Controller
    {
        private readonly IAIUserMemoryApi _memories;

        public AIUserMemoryController(IAIUserMemoryApi memories)
        {
            _memories = memories;
        }

        [HttpGet("/ai/memory")]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            return View(await BuildPageAsync(ct));
        }

        private async Task<AIUserMemoryPage> BuildPageAsync(CancellationToken ct)
        {
            var page = new AIUserMemoryPage();
            ApiResult<List<AIUserMemory>> result = await _memories.ListAsync(ct);

            if (result.Ok)
            {
                page.Memories = result.Data ?? new List<AIUserMemory>();
            }
            else
            {
                page.LoadError = result.Message;
            }

            return page;
        }

        [HttpPost("/ai/memory/save")]
        public async Task<IActionResult> Save(
            [Bind(Prefix = "Editor")] SaveAIUserMemoryForm form,
            CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                AIUserMemoryPage page = await BuildPageAsync(ct);
                page.Editor = form;
                return View("Index", page);
            }

            ApiResult<AIUserMemory> result = await _memories.SaveAsync(
                form.MemoryKey.Trim(), form.MemoryValue.Trim(), form.AllowInChat, ct);

            if (!result.Ok)
            {
                AIUserMemoryPage page = await BuildPageAsync(ct);
                page.Editor = form;
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Index", page);
            }

            TempData["Success"] = "Preference saved. You control whether it can be used in future chats.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/ai/memory/delete")]
        public async Task<IActionResult> Delete(string key, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                TempData["Error"] = "A preference key is required.";
                return RedirectToAction(nameof(Index));
            }

            ApiResult<bool> result = await _memories.DeleteAsync(key, ct);
            TempData[result.Ok ? "Success" : "Error"] = result.Ok
                ? "Saved preference deleted."
                : result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
