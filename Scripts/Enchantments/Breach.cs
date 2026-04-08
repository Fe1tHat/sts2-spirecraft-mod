using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 破甲（Breach）
    /// 在伤害结算前，按附魔等级降低目标当前格挡：
    /// - 降低比例 = 等级 * 25%
    /// - 等级上限 4（最高可清空格挡）
    /// </summary>
    public sealed class Breach : EnchantmentModel
    {
        private const string BlockBreakPercentVarKey = "BlockBreakPercent";
        private const decimal BlockBreakPercentPerLevel = 25m;

        public override bool ShowAmount => true;
        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar(BlockBreakPercentVarKey, 0m)
        ];

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override void RecalculateValues()
        {
            int level = ClampLevel(Amount);
            DynamicVars[BlockBreakPercentVarKey].BaseValue = level * BlockBreakPercentPerLevel;
        }

        public override async Task AfterDamageGiven(
            PlayerChoiceContext choiceContext,
            Creature dealer,
            DamageResult result,
            ValueProp props,
            Creature target,
            CardModel cardSource)
        {
            if (cardSource != Card)
            {
                return;
            }

            if (!IsPoweredAttack(props))
            {
                return;
            }

            if (target == null || target.IsPlayer || target.IsDead)
            {
                return;
            }

            if (result.TotalDamage <= 0 || target.Block <= 0m)
            {
                return;
            }

            int level = ClampLevel(Amount);
            decimal ratio = level * 0.25m;
            decimal lose = target.Block * ratio;
            if (lose <= 0m)
            {
                return;
            }

            if (lose > target.Block)
            {
                lose = target.Block;
            }

            await CreatureCmd.LoseBlock(target, lose);
        }

        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }

        private static int ClampLevel(int rawLevel)
        {
            if (rawLevel < 1)
            {
                return 1;
            }

            return rawLevel > 4 ? 4 : rawLevel;
        }
    }
}
