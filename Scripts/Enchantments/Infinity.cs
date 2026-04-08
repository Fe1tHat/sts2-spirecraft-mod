using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 无限（Infinity）。
    /// 当当前能量满足条件时，本次打出改为 0 费。
    /// </summary>
    public sealed class Infinity : EnchantmentModel
    {
        // 按需求：不显示等级数字。
        public override bool ShowAmount => false;

        public override bool HasExtraCardText => true;

        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack
                || cardType == CardType.Skill
                || cardType == CardType.Power;
        }

        // 条件判断：CanEnchant。
        public override bool CanEnchant(CardModel card)
        {
            if (!base.CanEnchant(card))
            {
                return false;
            }

            // X 费不纳入该附魔，避免 X 值结算逻辑冲突。
            if (card.EnergyCost.CostsX)
            {
                return false;
            }

            // 0 费和负费卡没有“变免费”的意义，直接过滤掉。
            return card.EnergyCost.GetWithModifiers(CostModifiers.None) > 0;
        }

        // 尝试执行：TryModifyEnergyCostInCombat。
        public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
        {
            modifiedCost = originalCost;

            // 只影响附魔所在卡牌。
            if (card != Card)
            {
                return false;
            }

            if (originalCost <= 0m)
            {
                return false;
            }

            PlayerCombatState playerCombatState = Card.Owner?.PlayerCombatState;
            if (playerCombatState == null)
            {
                return false;
            }

            // 当前能量满足条件时，本次打出免费。
            if (playerCombatState.Energy >= originalCost)
            {
                modifiedCost = 0m;
                return true;
            }

            return false;
        }
    }
}

