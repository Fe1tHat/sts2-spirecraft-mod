using System;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    public static class ImpalingAquaticTargetWhitelist
    {
        public static readonly HashSet<string> ExactMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "corpse_slug",
            "crusher",
            "fossil_stalker",
            "frog_knight",
            "haunted_ship",
            "lagavulin_matriarch",
            "phantasmal_gardener",
            "rocket",
            "seapunk",
            "sewer_clam",
            "skulking_colony",
            "sludge_spinner",
            "soul_fysh",
            "spiny_toad",
            "terror_eel",
            "toadpole",
            "waterfall_giant"
        };

        public static readonly HashSet<string> PrefixMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
        };

        public static bool IsWhitelisted(string monsterIdEntry)
        {
            if (string.IsNullOrWhiteSpace(monsterIdEntry))
            {
                return false;
            }

            if (ExactMonsterIds.Contains(monsterIdEntry))
            {
                return true;
            }

            foreach (string prefix in PrefixMonsterIds)
            {
                if (monsterIdEntry.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
