namespace CustomerSupport.Mvc.Models.Api
{
    // Matches AIUserMemoryResponseDTO from Chapter 5.1.
    public sealed class AIUserMemory
    {
        public string MemoryKey { get; set; } = string.Empty;
        public string MemoryValue { get; set; } = string.Empty;
        public bool AllowInChat { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
    }
}
