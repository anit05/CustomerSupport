using System.ComponentModel.DataAnnotations;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class SaveAIUserMemoryForm
    {
        [Required(ErrorMessage = "Enter a preference key.")]
        [StringLength(80, MinimumLength = 2,
            ErrorMessage = "The key must contain between 2 and 80 characters.")]
        public string MemoryKey { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the preference you want to save.")]
        [StringLength(1000, MinimumLength = 1,
            ErrorMessage = "The preference must contain at most 1,000 characters.")]
        public string MemoryValue { get; set; } = string.Empty;

        // Opt-in is intentionally unchecked by default.
        public bool AllowInChat { get; set; }
    }
}
