using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Orbs;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 引雷（Channeling）。
    /// 打出附魔牌后生成 1 颗闪电充能球。
    /// </summary>
    public sealed class Channeling : EnchantmentModel
    {
        public override bool ShowAmount => false;

        public override bool HasExtraCardText => true;

        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack || cardType == CardType.Skill;
        }

        // 事件处理：OnPlay。
        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Card?.Owner == null)
            {
                return;
            }

            // 生成 1 颗闪电球（与 Zap 的核心效果一致）。
            await OrbCmd.Channel<LightningOrb>(choiceContext, Card.Owner);
        }
    }
}

