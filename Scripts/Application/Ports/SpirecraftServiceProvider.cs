using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Application.UseCases.Disenchant;
using FeltHat.Spirecraft.Scripts.Application.UseCases.Enchant;
using FeltHat.Spirecraft.Scripts.Application.UseCases.Forge;
using FeltHat.Spirecraft.Scripts.Infrastructure.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Global provider slot used as a migration seam.
    /// Default implementation is no-op and keeps current legacy flow untouched.
    /// </summary>
    public static class SpirecraftServiceProvider
    {
        public static ISpirecraftServiceProvider Current { get; set; } = new DefaultServiceProvider();

        private sealed class DefaultServiceProvider : ISpirecraftServiceProvider
        {
            public INetworkSyncGateway NetworkSyncGateway { get; } = new LocalNetworkSyncGateway();
            public IEnchantService EnchantService { get; }
            public IForgeService ForgeService { get; }
            public IDisenchantService DisenchantService { get; }

            public DefaultServiceProvider()
            {
                EnchantService = new EnchantCardUseCase(NetworkSyncGateway);
                ForgeService = new ForgeCardUseCase(NetworkSyncGateway);
                DisenchantService = new DisenchantCardUseCase(NetworkSyncGateway);
            }
        }

        private sealed class NoopServiceProvider : ISpirecraftServiceProvider
        {
            public INetworkSyncGateway NetworkSyncGateway { get; } = new LocalNetworkSyncGateway();
            public IEnchantService EnchantService { get; } = new NoopEnchantService();
            public IForgeService ForgeService { get; } = new NoopForgeService();
            public IDisenchantService DisenchantService { get; } = new NoopDisenchantService();
        }

        private sealed class NoopEnchantService : IEnchantService
        {
            public Task<bool> ExecuteAsync(Player player)
            {
                return Task.FromResult(false);
            }
        }

        private sealed class NoopForgeService : IForgeService
        {
            public Task<bool> ExecuteAsync(Player player)
            {
                return Task.FromResult(false);
            }
        }

        private sealed class NoopDisenchantService : IDisenchantService
        {
            public Task<bool> ExecuteAsync(Player player)
            {
                return Task.FromResult(false);
            }
        }
    }
}
