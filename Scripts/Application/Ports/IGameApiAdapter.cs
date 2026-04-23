using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Runtime game API seam (CardCmd/NRun/VFX/etc).
    /// Application should call this interface, not static game APIs directly.
    /// </summary>
    public interface IGameApiAdapter
    {
        void ApplyEnchantment(CardModel card, EnchantmentModel enchantment, int level);
        void ClearEnchantment(CardModel card);
        void SpawnEnchantVfx(CardModel card);
    }
}
