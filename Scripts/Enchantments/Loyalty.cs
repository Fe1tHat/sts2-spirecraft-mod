using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 忠诚（Loyalty）
    /// 每回合前 N 次打出后回到手牌，N = 附魔等级（最多 3）。
    /// </summary>
    public sealed class Loyalty : EnchantmentModel
    {
        private const string MaxReturnPerTurnVarKey = "MaxReturnPerTurn";
        private const string UsesPerTurnVarKey = "UsesPerTurn";
        private int _usesThisTurn;

        public override bool ShowAmount => true;
        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar(MaxReturnPerTurnVarKey, 0m),
            new IntVar(UsesPerTurnVarKey, 0m)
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

            // 不能附魔给带“消耗”词条的牌。
            return !card.Keywords.Contains(CardKeyword.Exhaust);
        }

        public override void RecalculateValues()
        {
            int level = ClampLevel(Amount);
            DynamicVars[MaxReturnPerTurnVarKey].BaseValue = level;
            RefreshRemainingUsesVar(level);
        }

        public override Task BeforeCombatStart()
        {
            _usesThisTurn = 0;
            RefreshRemainingUsesVar();
            return Task.CompletedTask;
        }

        public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (player == Card.Owner)
            {
                _usesThisTurn = 0;
                RefreshRemainingUsesVar();
            }

            return Task.CompletedTask;
        }

        public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPosition(
            CardModel card,
            bool isAutoPlay,
            ResourceInfo resources,
            PileType pileType,
            CardPilePosition position)
        {
            if (card != Card || pileType == PileType.None)
            {
                return (pileType, position);
            }

            // 非法附魔场景（例如通过其他手段给了消耗牌）直接无效果。
            if (card.Keywords.Contains(CardKeyword.Exhaust))
            {
                return (pileType, position);
            }

            int level = ClampLevel(Amount);
            _usesThisTurn++;
            RefreshRemainingUsesVar(level);

            if (_usesThisTurn <= level)
            {
                return (PileType.Hand, position);
            }

            return (PileType.Discard, position);
        }

        private void RefreshRemainingUsesVar()
        {
            RefreshRemainingUsesVar(ClampLevel(Amount));
        }

        private void RefreshRemainingUsesVar(int level)
        {
            int remaining = Math.Max(0, level - _usesThisTurn);
            DynamicVars[UsesPerTurnVarKey].BaseValue = remaining;
            DynamicVars[MaxReturnPerTurnVarKey].BaseValue = level;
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
