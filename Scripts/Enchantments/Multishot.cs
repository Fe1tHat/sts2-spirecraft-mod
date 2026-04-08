using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 多重射击（Multishot）
    /// 每次打出都会额外重放一次。
    /// </summary>
    public sealed class Multishot : EnchantmentModel
    {
        private const string TimesKey = "Times";

        public override bool ShowAmount => false;
        public override bool HasExtraCardText => false;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar(TimesKey, 1m)
        ];

        protected override IEnumerable<IHoverTip> ExtraHoverTips =>
            new List<IHoverTip>
            {
                HoverTipFactory.Static(StaticHoverTip.ReplayDynamic, DynamicVars[TimesKey])
            };

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override void RecalculateValues()
        {
            DynamicVars[TimesKey].BaseValue = 1m;
        }

        public override int EnchantPlayCount(int originalPlayCount)
        {
            return originalPlayCount + 1;
        }
    }
}
