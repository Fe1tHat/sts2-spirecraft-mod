using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Application.DTO.Commands;
using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.Currency;
using FeltHat.Spirecraft.Scripts.RestSite;
using FeltHat.Spirecraft.Scripts.UI;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;

namespace FeltHat.Spirecraft.Scripts.Application.UseCases.Enchant
{
    /// <summary>
    /// Enchant flow use-case (Phase 2):
    /// keeps existing behavior while moving orchestration out of UI widget.
    /// </summary>
    public sealed class EnchantCardUseCase : IEnchantService
    {
        private readonly INetworkSyncGateway _networkSync;

        public EnchantCardUseCase(INetworkSyncGateway networkSync)
        {
            _networkSync = networkSync;
        }

        public async Task<bool> ExecuteAsync(Player player)
        {
            if (player == null)
            {
                return false;
            }

            EnchantCommand command = new EnchantCommand
            {
                PlayerNetId = player.NetId
            };

            return await _networkSync.ExecuteOrDispatchAsync(command, async () =>
            {
                var option = new EnchantRestSiteOption(player);
                if (!option.IsEnabled)
                {
                    bool hasLapis = LapisCurrency.Amount > 0;
                    bool hasEnchantableCard = EnchantChoicePool.CreateFullPool()
                        .Any(enchantment => player.Deck.Cards.Any(card => enchantment.CanEnchant(card)));
                    GD.Print($"[Spirecraft] Enchant flow disabled: lapis={LapisCurrency.Amount}, hasLapis={hasLapis}, hasEnchantableCard={hasEnchantableCard}");
                    return false;
                }

                bool applied = await option.OnSelect();
                if (applied)
                {
                    await option.DoLocalPostSelectVfx();
                    SpirecraftSfx.PlayEnchantComplete();
                }

                return applied;
            });
        }
    }
}
