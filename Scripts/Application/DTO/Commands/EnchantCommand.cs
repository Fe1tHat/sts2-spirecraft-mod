namespace FeltHat.Spirecraft.Scripts.Application.DTO.Commands
{
    /// <summary>
    /// Command envelope for enchant flow request.
    /// </summary>
    public sealed class EnchantCommand
    {
        public ulong PlayerNetId { get; init; }
    }
}

