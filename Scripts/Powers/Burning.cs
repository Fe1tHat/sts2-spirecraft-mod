using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace FeltHat.Spirecraft.Scripts.Powers
{
    /// <summary>
    /// 燃烧（Burning）。
    ///
    /// Debuff 效果。
    /// - 在持有者所属阵营的回合结束时触发；
    /// - 受到 damage = 层数 * 4 - 1 的伤害。
    /// </summary>
    public sealed class Burning : PowerModel
    {
        private const string BurningDamageVarKey = "BurningDamage";

        public override PowerType Type => PowerType.Debuff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override bool IsInstanced => false;

        public override bool AllowNegative => false;

        // 提供 smartDescription 的动态占位符，例如 {BurningDamage}。
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new IntVar(BurningDamageVarKey, 0m)
        ];

        // 方法逻辑：AfterApplied。
        public override Task AfterApplied(Creature applier, CardModel cardSource)
        {
            RefreshDynamicDamage();
            return Task.CompletedTask;
        }

        // 方法逻辑：AfterPowerAmountChanged。
        public override Task AfterPowerAmountChanged(PowerModel power, decimal amount, Creature applier, CardModel cardSource)
        {
            if (power == this)
            {
                RefreshDynamicDamage();
            }
            return Task.CompletedTask;
        }

        // 方法逻辑：AfterTurnEnd。
        public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
        {
            // 只在“持有者这一侧”的回合结束时结算。
            if (side != Owner.Side)
            {
                return;
            }

            int damage = CalculateTurnEndDamage();
            if (damage <= 0)
            {
                return;
            }

            await CreatureCmd.Damage(
                choiceContext,
                Owner,
                damage,
                ValueProp.Unblockable,
                Owner,
                null);
            // 减少一层。
            await PowerCmd.Decrement(this); 
        }

        // 计算数值：CalculateTurnEndDamage。
        private int CalculateTurnEndDamage()
        {
            return Amount * 4 - 1;
        }

        // 刷新表现：RefreshDynamicDamage。
        private void RefreshDynamicDamage()
        {
            DynamicVars[BurningDamageVarKey].BaseValue = CalculateTurnEndDamage();
        }
    }
}

