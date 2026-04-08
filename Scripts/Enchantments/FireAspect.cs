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
    /// 火焰附加（Fire Aspect）。
    /// 本附魔攻击牌命中怪物后施加 Burning。
    /// </summary>
    public sealed class FireAspect : EnchantmentModel
    {
        public override bool ShowAmount => true;

        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("BurningStacks", 0m)
        ];

        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        // 方法逻辑：RecalculateValues。
        public override void RecalculateValues()
        {
            DynamicVars["BurningStacks"].BaseValue = Amount;
        }

        /// <summary>
        /// 在伤害结算后触发。
        /// 仅处理本附魔牌造成的主动攻击伤害。
        /// </summary>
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

            if (result.TotalDamage <= 0)
            {
                return;
            }

            if (Amount <= 0)
            {
                return;
            }

            await PowerCmd.Apply<global::FeltHat.Spirecraft.Scripts.Powers.Burning>(
                target,
                Amount,
                dealer,
                cardSource);
        }

        // 条件判断：IsPoweredAttack。
        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }
    }
}

