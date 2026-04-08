using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 击退（Knockback）
    /// 仅攻击牌可附魔，命中敌人后施加临时降力（DarkShacklesPower）：
    /// 力量减少 = 等级 * 3，持续到目标回合结束。
    /// </summary>
    public sealed class Knockback : EnchantmentModel
    {
        private const string StrengthLossVarKey = "StrengthLoss";
        private const int StrengthLossPerLevel = 3;

        public override bool ShowAmount => true;
        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar(StrengthLossVarKey, 0m)
        ];

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override void RecalculateValues()
        {
            int level = Amount < 1 ? 1 : (Amount > 2 ? 2 : Amount);
            DynamicVars[StrengthLossVarKey].BaseValue = level * StrengthLossPerLevel;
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

            if (result.TotalDamage <= 0)
            {
                return;
            }

            decimal strengthLoss = DynamicVars[StrengthLossVarKey].BaseValue;
            if (strengthLoss <= 0m)
            {
                return;
            }

            await PowerCmd.Apply<DarkShacklesPower>(target, strengthLoss, dealer, cardSource);
        }

        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }
    }
}
