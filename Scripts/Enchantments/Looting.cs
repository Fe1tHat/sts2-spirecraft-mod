using FeltHat.Spirecraft.Scripts.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 抢夺（Looting）
    /// 仅可附魔攻击牌。斩杀时为玩家添加三种抢夺 Buff。
    /// </summary>
    public sealed class Looting : EnchantmentModel
    {
        private const decimal ChancePerLevel = 0.1m;
        private const decimal PercentFactor = 100m;

        public override bool ShowAmount => true;

        public override bool HasExtraCardText => true;

        protected override List<DynamicVar> CanonicalVars =>
        [
            new IntVar("ProcChancePercent", 0m),
            new IntVar("BuffStacks", 0m)
        ];

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override void RecalculateValues()
        {
            decimal chancePercent = Math.Min(PercentFactor, Amount * ChancePerLevel * PercentFactor);
            DynamicVars["ProcChancePercent"].BaseValue = chancePercent;
            DynamicVars["BuffStacks"].BaseValue = Math.Max(0, Amount);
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

            if (!result.WasTargetKilled || target == null || !target.IsDead)
            {
                return;
            }

            int stacks = Math.Max(0, Amount);
            if (stacks <= 0)
            {
                return;
            }

            Player owner = Card.Owner;
            Creature ownerCreature = owner.Creature;
            AbstractRoom currentRoom = owner.RunState?.CurrentRoom;
            CombatRoom combatRoom = currentRoom as CombatRoom;
            Rng rng = Card.Owner.PlayerRng.Rewards;
            decimal chance = Math.Min(1m, stacks * ChancePerLevel);
            bool isCombatEndingNow = ownerCreature.CombatState?.Enemies.All(e => e.IsDead) ?? false;

            if (RollChance(rng, chance))
            {
                if (isCombatEndingNow && combatRoom != null)
                {
                    for (int i = 0; i < stacks; i++)
                    {
                        combatRoom.AddExtraReward(owner, new PotionReward(owner));
                    }
                }
                else
                {
                    await PowerCmd.Apply<PotionPlunderPower>(ownerCreature, stacks, ownerCreature, cardSource);
                }
            }

            if (RollChance(rng, chance))
            {
                if (isCombatEndingNow && combatRoom != null)
                {
                    int minGold = combatRoom.Encounter?.MinGoldReward ?? 10;
                    int maxGold = combatRoom.Encounter?.MaxGoldReward ?? 20;
                    for (int i = 0; i < stacks; i++)
                    {
                        combatRoom.AddExtraReward(owner, new GoldReward(minGold, maxGold, owner));
                    }
                }
                else
                {
                    await PowerCmd.Apply<GoldPlunderPower>(ownerCreature, stacks, ownerCreature, cardSource);
                }
            }

            if (RollChance(rng, chance))
            {
                if (isCombatEndingNow && combatRoom != null)
                {
                    for (int i = 0; i < stacks; i++)
                    {
                        combatRoom.AddExtraReward(
                            owner,
                            new CardReward(CardCreationOptions.ForRoom(owner, combatRoom.RoomType), 3, owner));
                    }
                }
                else
                {
                    await PowerCmd.Apply<CardPlunderPower>(ownerCreature, stacks, ownerCreature, cardSource);
                }
            }
        }

        private static bool IsPoweredAttack(ValueProp props)
        {
            return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
        }

        private static bool RollChance(Rng rng, decimal chance)
        {
            return (decimal)rng.NextDouble() < chance;
        }
    }
}
