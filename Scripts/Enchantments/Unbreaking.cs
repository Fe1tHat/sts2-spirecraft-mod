using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using System;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 耐久（Unbreaking）
    /// 规则：
    /// 1) 仅可附魔到带「消耗」关键词的卡。
    /// 2) 每次打出时，进入消耗堆的概率 = 100 / (等级 + 1) %。
    ///    - 1级：50%
    ///    - 2级：33.33%
    ///    - 3级：25%
    /// 3) 若通过其他手段把该附魔赋予非消耗卡，则不生效。
    /// </summary>
    public sealed class Unbreaking : EnchantmentModel
    {
        private const string ExhaustChancePercentVarKey = "ExhaustChancePercent";

        public override bool ShowAmount => true;
        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar(ExhaustChancePercentVarKey, 0m)
        ];

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack || cardType == CardType.Skill;
        }

        public override bool CanEnchant(CardModel card)
        {
            if (!base.CanEnchant(card))
            {
                return false;
            }

            return card.Keywords.Contains(CardKeyword.Exhaust);
        }

        public override void RecalculateValues()
        {
            int level = ClampLevel(Amount);
            decimal percent = 100m / (level + 1);
            DynamicVars[ExhaustChancePercentVarKey].BaseValue = Math.Floor(percent);
        }

        public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPosition(
            CardModel card,
            bool isAutoPlay,
            ResourceInfo resources,
            PileType pileType,
            CardPilePosition position)
        {
            if (card != Card)
            {
                return (pileType, position);
            }

            if (pileType == PileType.None)
            {
                return (pileType, position);
            }

            // 强行附到非「消耗」卡时，不改变原行为（无效果）。
            if (!card.Keywords.Contains(CardKeyword.Exhaust))
            {
                return (pileType, position);
            }

            int level = ClampLevel(Amount);
            decimal exhaustChance = 1m / (level + 1m);

            Player owner = card.Owner;
            Rng rng = owner?.PlayerRng?.Rewards;
            if (rng == null)
            {
                return (PileType.Exhaust, position);
            }

            bool shouldExhaust = (decimal)rng.NextDouble() < exhaustChance;
            return shouldExhaust
                ? (PileType.Exhaust, position)
                : (PileType.Discard, position);
        }

        private static int ClampLevel(int rawLevel)
        {
            if (rawLevel < 1)
            {
                return 1;
            }

            return rawLevel > 3 ? 3 : rawLevel;
        }
    }
}
