using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 穿刺（Impaling）
    /// 仅攻击牌可附魔；对水生类怪物造成额外伤害（每级 +3）。
    /// </summary>
    public sealed class Impaling : EnchantmentModel
    {
        private const decimal DamagePerLevel = 3m;

        public override bool ShowAmount => true;
        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("BonusDamage", 0m)
        ];

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override void RecalculateValues()
        {
            DynamicVars["BonusDamage"].BaseValue = Amount * DamagePerLevel;
        }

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

            if (!IsAquaticTarget(target))
            {
                return 0m;
            }

            return Amount * DamagePerLevel;
        }

        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }

        private static bool IsAquaticTarget(Creature target)
        {
            if (target == null || target.IsPlayer || target.Monster == null)
            {
                return false;
            }

            return ImpalingAquaticTargetWhitelist.IsWhitelisted(target.Monster.Id.Entry);
        }
    }
}
