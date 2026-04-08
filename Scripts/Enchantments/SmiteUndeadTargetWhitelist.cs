using System;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 亡灵杀手（Smite）目标白名单配置。
    ///
    /// 维护方式。
    /// - 精确怪物 ID：ExactMonsterIds。
    /// - 同前缀的一组怪物：PrefixMonsterIds。
    ///
    /// 你后续要支持更多亡灵怪物时，只需要修改这个文件。
    /// </summary>
    public static class SmiteUndeadTargetWhitelist
    {
        /// <summary>
        /// 精确匹配：完全等于某个怪物 Id.Entry 才命中。
        /// </summary>
        public static readonly HashSet<string> ExactMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            // 你指定的示例怪物：知识恶魔。
            "assassin_ruby_raider",
            "axe_ruby_raider",
            "brute_ruby_raider",
            "calcified_cultist",
            "crossbow_ruby_raider",
            "damp_cultist",
            "devoted_sculptor",
            "door",
            "doormaker",
            "eye_with_teeth",
            "flail_knight",
            "fogmog",
            "gas_bomb",
            "haunted_ship",
            "inklet",
            "knowledge_demon",
            "living_fog",
            "mecha_knight",
            "parafright",
            "phantasmal_gardener",
            "queen",
            "scroll_of_biting",
            "skulking_colony",
            "soul_fysh",
            "soul_nexus",
            "spectral_knight",
            "test_subject",
            "torch_head_amalgam",
            "tracker_ruby_raider",
            "vantom"
        };

        /// <summary>
        /// 前缀匹配：以该前缀开头的怪物 Id.Entry 都算命中。
        /// </summary>
        public static readonly HashSet<string> PrefixMonsterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            // 示例："undead_"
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

