using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Powers
{
    /// <summary>
    /// 抢夺药水：每层在战斗奖励中额外提供 1 份药水奖励。
    /// </summary>
    public sealed class PotionPlunderPower : PowerModel
    {
        private const string ExtraRewardCountVarKey = "ExtraRewardCount";

        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new IntVar(ExtraRewardCountVarKey, 0m)
        ];

        public override Task AfterApplied(Creature applier, CardModel cardSource)
        {
            RefreshDynamicVars();
            return Task.CompletedTask;
        }

        public override Task AfterPowerAmountChanged(PowerModel power, decimal amount, Creature applier, CardModel cardSource)
        {
            if (power == this)
            {
                RefreshDynamicVars();
            }

            return Task.CompletedTask;
        }

        public override Task AfterCombatEnd(CombatRoom room)
        {
            if (Owner?.Player == null || Amount <= 0)
            {
                return Task.CompletedTask;
            }

            for (int i = 0; i < Amount; i++)
            {
                room.AddExtraReward(Owner.Player, new PotionReward(Owner.Player));
            }

            return Task.CompletedTask;
        }

        private void RefreshDynamicVars()
        {
            DynamicVars[ExtraRewardCountVarKey].BaseValue = Amount;
        }
    }
}
