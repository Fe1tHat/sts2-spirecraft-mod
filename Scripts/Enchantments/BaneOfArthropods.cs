using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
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
    /// 节肢杀手（Bane of Arthropods）。
    ///
    /// 效果。
    /// - 只能附魔在攻击牌上；
    /// - 对白名单中的“节肢类怪物”造成额外伤害。
    /// - 每一级附魔 +3 点伤害。
    ///
    /// 目标识别规则已经拆到 BaneOfArthropodsTargetWhitelist。
    /// 后续扩展怪物时只改白名单文件即可。
    /// </summary>
    public sealed class BaneOfArthropods : EnchantmentModel
    {
        private const decimal DamagePerLevel = 3m;

        // 在卡牌附魔角标中显示等级。
        public override bool ShowAmount => true;

        // 在卡牌文本区显示附魔额外描述。
        public override bool HasExtraCardText => true;

        // 动态变量：用于文案显示当前等级对应的加伤值。
        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("BonusDamage", 0m)
        ];

        /// <summary>
        /// 仅允许攻击牌附魔。
        /// </summary>
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        /// <summary>
        /// 根据附魔等级更新文案变量（每级 +3）。
        /// </summary>
        public override void RecalculateValues()
        {
            DynamicVars["BonusDamage"].BaseValue = Amount * DamagePerLevel;
        }

        /// <summary>
        /// 目标敏感加伤。
        /// 只有当来源牌是本附魔牌，且目标命中白名单时才加伤。
        ///
        /// 这里使用 ModifyDamageAdditive（而不是 EnchantDamageAdditive），
        /// 因为它能拿到 target 和 cardSource，便于做目标过滤。
        /// </summary>
        public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource)
        {
            if (cardSource != Card)
            {
                return 0m;
            }

            if (!IsPoweredAttack(props))
            {
                return 0m;
            }

            if (!IsArthropodTarget(target))
            {
                return 0m;
            }

            return Amount * DamagePerLevel;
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

            if (!IsArthropodTarget(target))
            {
                return;
            }

            if (result.TotalDamage <= 0)
            {
                return;
            }

            if (target == null || target.IsDead)
            {
                return;
            }

            await PowerCmd.Apply<SlowPower>(target, 1m, dealer, cardSource);
        }

        /// <summary>
        /// 与 Core 内部判定保持一致：Move 且非 Unpowered。
        /// </summary>
        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }

        /// <summary>
        /// 节肢类目标判定：委托给可配置白名单。
        /// </summary>
        private static bool IsArthropodTarget(Creature target)
        {
            if (target == null || target.IsPlayer || target.Monster == null)
            {
                return false;
            }

            return BaneOfArthropodsTargetWhitelist.IsWhitelisted(target.Monster.Id.Entry);
        }
    }
}

