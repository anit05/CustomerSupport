using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class AIUserMemoryPage
    {
        public IReadOnlyList<AIUserMemory> Memories { get; set; }
            = Array.Empty<AIUserMemory>();

        public SaveAIUserMemoryForm Editor { get; set; } = new();
        public string? LoadError { get; set; }
    }
}
