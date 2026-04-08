using System;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 节肢杀手目标白名单配置。
    ///
    /// 维护方式。
    /// 1) 你后续要新增虫类怪物时，优先把怪物 Id.Entry 加到这里。
    /// 2) 精确匹配放到 ExactMonsterIds。
    /// 3) 一组同前缀怪物放到 PrefixMonsterIds（例如同系列分段怪）。
    ///
    /// 备注。
    /// - 这里使用 OrdinalIgnoreCase，避免大小写差异导致漏判。
    /// - 当前先把 decimillipede_segment 系列纳入白名单。
    /// </summary>
    public static class BaneOfArthropodsTargetWhitelist
    {
        /// <summary>
        /// 精确匹配：完全等于某个怪物 Id.Entry 才命中。
        /// </summary>
        public static readonly HashSet<string> ExactMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            // 示例。spider_queen"
        };

        /// <summary>
        /// 前缀匹配：以该前缀开头的怪物 Id.Entry 都算命中。
        /// </summary>
        public static readonly HashSet<string> PrefixMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "bowlbug_egg",
            "bowlbug_nectar",
            "bowlbug_rock",
            "bowlbug_silk",
            "crusher",
            "decimillipede_segment",
            "entomancer",
            "exoskeleton",
            "flyconid",
            "fuzzy_wurm_crawler",
            "hatchling",
            "hunter_killer",
            "louse_progenitor",
            "myte",
            "ovicopter",
            "phrog_parasite",
            "rocket",
            "shrinker_beetle",
            "slumbering_beetle",
            "tough_egg",
            "thieving_hopper",
            "tunneler",
            "wriggler"
        };

        /// <summary>
        /// 判断某个怪物 Id.Entry 是否在白名单中。
        /// </summary>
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

