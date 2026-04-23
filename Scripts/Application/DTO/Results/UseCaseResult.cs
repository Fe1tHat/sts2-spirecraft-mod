namespace FeltHat.Spirecraft.Scripts.Application.DTO.Results
{
    /// <summary>
    /// Generic result container for use-case execution.
    /// Phase 2 keeps bool-return interfaces for compatibility; this DTO is reserved for gradual migration.
    /// </summary>
    public sealed class UseCaseResult
    {
        public bool Success { get; init; }
        public string Reason { get; init; } = string.Empty;

        public static UseCaseResult Ok() => new() { Success = true };

        public static UseCaseResult Fail(string reason) => new()
        {
            Success = false,
            Reason = reason ?? string.Empty
        };
    }
}
