using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Application.DTO.Commands;
using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.Currency;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.RestSite;
using FeltHat.Spirecraft.Scripts.UI;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace FeltHat.Spirecraft.Scripts.Application.UseCases.Forge
{
    /// <summary>
    /// Anvil forge flow use-case (Phase 2):
    /// preserves existing behavior while moving orchestration out of UI widget.
    /// </summary>
    public sealed class ForgeCardUseCase : IForgeService
    {
        private readonly INetworkSyncGateway _networkSync;

        public ForgeCardUseCase(INetworkSyncGateway networkSync)
        {
            _networkSync = networkSync;
        }

        public async Task<bool> ExecuteAsync(Player player)
        {
            if (player == null)
            {
                return false;
            }

            AnvilForgeChoiceResult result = await AnvilForgeChoiceOverlay.PickAsync(player);
            if (result == null || result.Card == null || result.Choice == null)
            {
                return false;
            }

            if (!result.Choice.Enchantment.CanEnchant(result.Card))
            {
                return false;
            }

            ForgeCommand command = new ForgeCommand
            {
                PlayerNetId = player.NetId,
                CardEntryId = result.Card.Id.Entry,
                EnchantmentEntryId = result.Choice.Enchantment.Id.Entry,
                EnchantmentLevel = result.Choice.Amount,
                BookEnchantId = EnchantmentRegistry.Get(result.Book.Kind).EnchantId,
                BookLevel = result.Book.Level
            };

            return await _networkSync.ExecuteOrDispatchAsync(command, () =>
            {
                if (!EnchantedBookInventory.TryConsume(result.Book))
                {
                    return Task.FromResult(false);
                }

                CardCmd.Enchant(result.Choice.Enchantment.ToMutable(), result.Card, result.Choice.Amount);

                NCardEnchantVfx vfx = NCardEnchantVfx.Create(result.Card);
                if (vfx != null)
                {
                    NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(vfx);
                }

                SpirecraftSfx.PlayForgeComplete();
                return Task.FromResult(true);
            });
        }
    }
}
