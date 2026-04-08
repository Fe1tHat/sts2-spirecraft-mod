using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    [HarmonyPatch(typeof(RewardsSet), nameof(RewardsSet.WithRewardsFromRoom))]
    public static class EliteEnchantedBookRewardPatch
    {
        private const decimal EliteBookDropChance = 1.00m;

        [HarmonyPostfix]
        private static void Postfix(RewardsSet __instance, AbstractRoom room)
        {
            if (room?.RoomType != RoomType.Elite)
            {
                return;
            }

            if (__instance.Rewards.Any(r => r is EnchantedBookReward))
            {
                return;
            }

            decimal roll = (decimal)__instance.Player.PlayerRng.Rewards.NextDouble();
            if (roll >= EliteBookDropChance)
            {
                return;
            }

            EnchantedBookKind kind = EnchantmentRegistry.RollRandomEliteBook(__instance.Player.PlayerRng.Rewards);
            int maxLevel = EnchantmentRegistry.GetMaxLevel(kind);
            __instance.Rewards.Add(new EnchantedBookReward(__instance.Player, kind, maxLevel));
        }
    }
}
