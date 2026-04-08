using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    public sealed class SweepingEdge : EnchantmentModel
    {
        // UI 上显示附魔等级。
        public override bool ShowAmount => true;

        // 该附魔会在卡牌文本中附加额外说明。
        public override bool HasExtraCardText => true;

        // 动态变量：用于在本地化文案里显示当前溅射百分比。
        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("SplashPercent", 0m)
        ];

        // 仅允许攻击牌附魔。
        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        // 仅允许单体敌人目标的攻击牌附魔。
        // 条件判断：CanEnchant。
        public override bool CanEnchant(CardModel card)
        {
            if (!base.CanEnchant(card))
            {
                return false;
            }

            if (card.TargetType != TargetType.AnyEnemy)
            {
                return false;
            }

            return true;
        }

        // 不需要在附魔应用到卡牌时修改卡牌属性。
        // 事件处理：OnEnchant。
        protected override void OnEnchant()
        {

        }

        // 同步更新动态文案变量：N/(N+1) 转换为百分比。
        // 方法逻辑：RecalculateValues。
        public override void RecalculateValues()
        {
            decimal percent = Amount <= 0 ? 0m : (decimal)Amount * 100m / (Amount + 1m);
            DynamicVars["SplashPercent"].BaseValue = percent;
        }

        // 具体效果不依赖 OnPlay，而是依赖命中后的伤害回调。
        // 事件处理：OnPlay。
        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            await Task.CompletedTask;
        }

        // 当造成伤害后触发：若来源是本附魔卡，且为主攻击伤害。
        // 则对主目标以外的其它可命中敌人造成溅射伤害。
        public override async Task AfterDamageGiven(
            PlayerChoiceContext choiceContext,
            Creature dealer,
            DamageResult result,
            ValueProp props,
            Creature target,
            CardModel cardSource)
        {
            // 只响应本附魔绑定卡牌造成的伤害。
            if (cardSource != Card)
            {
                return;
            }

            // 只响应“攻击牌主伤害”。二段溅射会带 Unpowered 标记，避免递归触发。
            if (!IsPoweredAttack(props))
            {
                return;
            }

            // 命中即触发（包含被格挡），因此判定 TotalDamage。
            if (result.TotalDamage <= 0)
            {
                return;
            }

            CombatState combatState = target.CombatState;
            if (combatState == null)
            {
                return;
            }

            List<Creature> otherEnemies = combatState
                .GetTeammatesOf(target)
                .Where(c => c != target && c.IsHittable && !c.IsDead)
                .ToList();

            if (otherEnemies.Count == 0)
            {
                return;
            }

            // 溅射比例：N/(N+1)，N 为附魔等级。
            decimal ratio = Amount <= 0 ? 0m : (decimal)Amount / (Amount + 1m);
            // 以主目标本次命中的总伤害为基数，保证被格挡时也会溅射。
            decimal splashDamage = result.TotalDamage * ratio;

            if (splashDamage <= 0m)
            {
                return;
            }

            await CreatureCmd.Damage(
                choiceContext,
                otherEnemies,
                splashDamage,
                DamageProps.cardUnpowered,
                Card.Owner.Creature,
                Card);
        }

        // 外部模组程序集无法使用 Core 内部扩展方法，这里本地实现等价判断。
        // 条件判断：IsPoweredAttack。
        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }
    }
}

