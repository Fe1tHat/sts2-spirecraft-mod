using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 消失诅咒（Curse of Vanishing）。
    /// 附魔牌会在下一场战斗结束后从卡组中删除。
    /// </summary>
    public sealed class CurseOfVanishing : EnchantmentModel
    {
        public override bool ShowAmount => false;

        public override bool HasExtraCardText => true;

        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack
                || cardType == CardType.Skill
                || cardType == CardType.Power;
        }

        // 方法逻辑：AfterCombatEnd。
        public override async Task AfterCombatEnd(CombatRoom room)
        {
            // 优先拿牌库中的“原始版本”。
            CardModel deckCard = Card.DeckVersion ?? Card;
            CardPile pile = deckCard.Pile;

            // 不在牌库里则不处理（临时牌等）。
            if (pile == null || pile.Type != PileType.Deck)
            {
                return;
            }

            await CardPileCmd.RemoveFromDeck(deckCard);
        }
    }
}

