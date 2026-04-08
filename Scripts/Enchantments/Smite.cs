using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 亡灵杀手（Smite。
    ///
    /// 效果。
    /// - 只能附魔在攻击牌上；
    /// - 对白名单中的亡灵怪物造成额外伤害。
    /// - 每一级附。+3 点伤害。
    ///
    /// 白名单规则在 SmiteUndeadTargetWhitelist 中维护。
    /// </summary>
    public sealed class Smite : EnchantmentModel
    {
        private const decimal DamagePerLevel = 3m;

        public override bool ShowAmount => true;

        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("BonusDamage", 0m)
        ];

        // 条件判断：CanEnchantCardType。
        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        // 方法逻辑：RecalculateValues。
        public override void RecalculateValues()
        {
            DynamicVars["BonusDamage"].BaseValue = Amount * DamagePerLevel;
        }

        /// <summary>
        /// 目标敏感加伤：仅对本附魔牌命中的亡灵白名单目标生效。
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

            if (!IsUndeadTarget(target))
            {
                return 0m;
            }

            return Amount * DamagePerLevel;
        }

        // 条件判断：IsPoweredAttack。
        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }

        // 条件判断：IsUndeadTarget。
        private static bool IsUndeadTarget(Creature target)
        {
            if (target == null || target.IsPlayer || target.Monster == null)
            {
                return false;
            }

            return SmiteUndeadTargetWhitelist.IsWhitelisted(target.Monster.Id.Entry);
        }
    }
}

