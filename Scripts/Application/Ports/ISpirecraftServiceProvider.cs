namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Central service provider seam used by UI entry points.
    /// Phase 1: keeps legacy behavior unchanged while enabling future DI migration.
    /// </summary>
    public interface ISpirecraftServiceProvider
    {
        IEnchantService EnchantService { get; }
        IForgeService ForgeService { get; }
        IDisenchantService DisenchantService { get; }
        INetworkSyncGateway NetworkSyncGateway { get; }
    }
}
