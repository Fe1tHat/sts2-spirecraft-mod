namespace FeltHat.Spirecraft.Scripts.Application.DTO.Commands
{
    /// <summary>
    /// Command envelope for anvil forge execution.
    /// </summary>
    public sealed class ForgeCommand
    {
        public ulong PlayerNetId { get; init; }
        public string CardEntryId { get; init; } = string.Empty;
        public string EnchantmentEntryId { get; init; } = string.Empty;
        public int EnchantmentLevel { get; init; }
        // Stable protocol key for cross-version/network compatibility.
        public string BookEnchantId { get; init; } = string.Empty;
        public int BookLevel { get; init; }
    }
}
