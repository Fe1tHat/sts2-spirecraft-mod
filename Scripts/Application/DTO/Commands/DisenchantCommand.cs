namespace FeltHat.Spirecraft.Scripts.Application.DTO.Commands
{
    /// <summary>
    /// Command envelope for grindstone disenchant execution.
    /// </summary>
    public sealed class DisenchantCommand
    {
        public ulong PlayerNetId { get; init; }
        public string CardEntryId { get; init; } = string.Empty;
        public string EnchantmentEntryId { get; init; } = string.Empty;
        public int EnchantmentLevel { get; init; }
    }
}

