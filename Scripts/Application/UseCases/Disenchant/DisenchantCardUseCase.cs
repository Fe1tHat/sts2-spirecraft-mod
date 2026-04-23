using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Application.DTO.Commands;
using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.RestSite;
using FeltHat.Spirecraft.Scripts.UI;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Application.UseCases.Disenchant
{
    /// <summary>
    /// Grindstone disenchant flow use-case (Phase 2):
    /// preserves existing behavior while moving orchestration out of UI widget.
    /// </summary>
    public sealed class DisenchantCardUseCase : IDisenchantService
    {
        private readonly INetworkSyncGateway _networkSync;

        public DisenchantCardUseCase(INetworkSyncGateway networkSync)
        {
            _networkSync = networkSync;
        }

        public async Task<bool> ExecuteAsync(Player player)
        {
            if (player == null)
            {
                return false;
            }

            CardModel selectedCard = await GrindstoneChoiceOverlay.PickAsync(player);
            if (selectedCard == null || selectedCard.Enchantment == null)
            {
                return false;
            }

            DisenchantCommand command = new DisenchantCommand
            {
                PlayerNetId = player.NetId,
                CardEntryId = selectedCard.Id.Entry,
                EnchantmentEntryId = selectedCard.Enchantment.Id.Entry,
                EnchantmentLevel = selectedCard.Enchantment.Amount
            };

            return await _networkSync.ExecuteOrDispatchAsync(command, () =>
            {
                CardCmd.ClearEnchantment(selectedCard);
                SpirecraftSfx.PlayDisenchantComplete();
                return Task.FromResult(true);
            });
        }
    }
}
