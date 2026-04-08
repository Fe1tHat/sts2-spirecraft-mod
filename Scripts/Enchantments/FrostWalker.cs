using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Orbs;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 冰霜行者（Frost Walker）。
    /// 打出附魔牌后生成 1 颗冰霜充能球。
    /// </summary>
    public sealed class FrostWalker : EnchantmentModel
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

            await OrbCmd.Channel<FrostOrb>(choiceContext, Card.Owner);
        }
    }
}

