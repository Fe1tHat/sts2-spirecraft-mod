using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 快速装填（Quick Charge）
    /// 仅攻击牌和技能牌可附魔，等级固定 1，不显示等级数字。
    /// 打出后把自身放回抽牌堆顶部。
    /// </summary>
    public sealed class QuickCharge : EnchantmentModel
    {
        public override bool ShowAmount => false;
        public override bool HasExtraCardText => true;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack || cardType == CardType.Skill;
        }

        public override bool CanEnchant(CardModel card)
        {
            if (!base.CanEnchant(card))
            {
                return false;
            }

            return !card.Keywords.Contains(CardKeyword.Exhaust);
        }

        public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPosition(
            CardModel card,
            bool isAutoPlay,
            ResourceInfo resources,
            PileType pileType,
            CardPilePosition position)
        {
            if (card != Card || pileType == PileType.None)
            {
                return (pileType, position);
            }

            return (PileType.Draw, CardPilePosition.Top);
        }
    }
}
