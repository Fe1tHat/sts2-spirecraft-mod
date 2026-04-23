using System;
using FeltHat.Spirecraft.Scripts.Application.Ports;

namespace FeltHat.Spirecraft.Scripts.Domain.Rewards
{
    /// <summary>
    /// Controls level-roll probabilities for enchant offer slots.
    /// Larger exponent means stronger tendency towards higher levels.
    /// </summary>
    public static class RewardRollPolicy
    {
        // Slot 1/2/3 level bias exponents (externalized for easy tuning).
        public const double Slot1Exponent = 1.8d;
        public const double Slot2Exponent = 2.4d;
        public const double Slot3Exponent = 3.0d;

        public static int RollLevelForSlot(IRngProvider rng, int slot, int minLevel, int maxLevel)
        {
            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }

            if (maxLevel <= minLevel)
            {
                return minLevel;
            }

            int count = maxLevel - minLevel + 1;
            double exponent = GetExponentForSlot(slot);

            // Weighted discrete sampling: every level is reachable;
            // higher levels receive larger weights according to exponent.
            double total = 0d;
            for (int i = 0; i < count; i++)
            {
                total += GetWeightForIndex(i, exponent);
            }

            double roll = rng.NextDouble() * total;
            double acc = 0d;
            for (int i = 0; i < count; i++)
            {
                acc += GetWeightForIndex(i, exponent);
                if (roll <= acc)
                {
                    return minLevel + i;
                }
            }

            return maxLevel;
        }

        private static double GetExponentForSlot(int slot)
        {
            return slot switch
            {
                1 => Slot1Exponent,
                2 => Slot2Exponent,
                _ => Slot3Exponent
            };
        }

        private static double GetWeightForIndex(int zeroBasedIndex, double exponent)
        {
            int oneBased = zeroBasedIndex + 1;
            return Math.Pow(oneBased, exponent);
        }
    }
}

