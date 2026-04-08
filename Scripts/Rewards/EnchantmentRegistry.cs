using System.Collections.Generic;
using System.Linq;
using FeltHat.Spirecraft.Scripts.Enchantments;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    public static class EnchantmentRegistry
    {
        private static readonly IReadOnlySet<CardType> AttackOnly = new HashSet<CardType>
        {
            CardType.Attack
        };

        private static readonly IReadOnlySet<CardType> SkillOnly = new HashSet<CardType>
        {
            CardType.Skill
        };

        private static readonly IReadOnlySet<CardType> AttackAndSkill = new HashSet<CardType>
        {
            CardType.Attack,
            CardType.Skill
        };

        private static readonly IReadOnlySet<CardType> AnyCardType = new HashSet<CardType>
        {
            CardType.Attack,
            CardType.Skill,
            CardType.Power
        };

        private static readonly List<EnchantmentDefinition> Definitions =
        [
            new EnchantmentDefinition(EnchantedBookKind.SweepingEdge, "横扫之刃", EnchantmentRarityTier.Common, AttackOnly, 1, 3, 100, () => ModelDb.Enchantment<SweepingEdge>()),
            new EnchantmentDefinition(EnchantedBookKind.Unbreaking, "耐久", EnchantmentRarityTier.Common, AttackAndSkill, 1, 3, 95, () => ModelDb.Enchantment<Unbreaking>()),
            new EnchantmentDefinition(EnchantedBookKind.Knockback, "击退", EnchantmentRarityTier.Common, AttackOnly, 1, 2, 90, () => ModelDb.Enchantment<Knockback>()),
            new EnchantmentDefinition(EnchantedBookKind.Breach, "破甲", EnchantmentRarityTier.Common, AttackOnly, 1, 4, 88, () => ModelDb.Enchantment<Breach>()),
            new EnchantmentDefinition(EnchantedBookKind.Piercing, "穿透", EnchantmentRarityTier.Common, AttackOnly, 1, 1, 87, () => ModelDb.Enchantment<Piercing>()),
            new EnchantmentDefinition(EnchantedBookKind.Impaling, "穿刺", EnchantmentRarityTier.Common, AttackOnly, 1, 5, 86, () => ModelDb.Enchantment<Impaling>()),
            new EnchantmentDefinition(EnchantedBookKind.QuickCharge, "快速装填", EnchantmentRarityTier.Common, AttackAndSkill, 1, 1, 84, () => ModelDb.Enchantment<QuickCharge>()),

            new EnchantmentDefinition(EnchantedBookKind.BaneOfArthropods, "节肢杀手", EnchantmentRarityTier.Uncommon, AttackOnly, 1, 5, 80, () => ModelDb.Enchantment<BaneOfArthropods>()),
            new EnchantmentDefinition(EnchantedBookKind.Smite, "亡灵杀手", EnchantmentRarityTier.Uncommon, AttackOnly, 1, 5, 80, () => ModelDb.Enchantment<Smite>()),
            new EnchantmentDefinition(EnchantedBookKind.FireAspect, "火焰附加", EnchantmentRarityTier.Uncommon, AttackOnly, 1, 2, 75, () => ModelDb.Enchantment<FireAspect>()),
            new EnchantmentDefinition(EnchantedBookKind.Looting, "抢夺", EnchantmentRarityTier.Uncommon, AttackOnly, 1, 3, 70, () => ModelDb.Enchantment<Looting>()),
            new EnchantmentDefinition(EnchantedBookKind.Infinity, "无限", EnchantmentRarityTier.Uncommon, AnyCardType, 1, 1, 45, () => ModelDb.Enchantment<Infinity>()),
            new EnchantmentDefinition(EnchantedBookKind.Channeling, "引雷", EnchantmentRarityTier.Uncommon, AnyCardType, 1, 1, 45, () => ModelDb.Enchantment<Channeling>()),
            new EnchantmentDefinition(EnchantedBookKind.Loyalty, "忠诚", EnchantmentRarityTier.Uncommon, AttackAndSkill, 1, 3, 45, () => ModelDb.Enchantment<Loyalty>()),
            new EnchantmentDefinition(EnchantedBookKind.FrostWalker, "冰霜行者", EnchantmentRarityTier.Uncommon, AnyCardType, 1, 1, 25, () => ModelDb.Enchantment<FrostWalker>()),

            new EnchantmentDefinition(EnchantedBookKind.Multishot, "多重射击", EnchantmentRarityTier.Rare, AttackOnly, 1, 1, 35, () => ModelDb.Enchantment<Multishot>()),

            new EnchantmentDefinition(EnchantedBookKind.CurseOfVanishing, "消失诅咒", EnchantmentRarityTier.Treasure, AnyCardType, 1, 1, 10, () => ModelDb.Enchantment<CurseOfVanishing>())
        ];

        private static readonly Dictionary<EnchantedBookKind, EnchantmentDefinition> ByKind =
            Definitions.ToDictionary(d => d.Kind, d => d);

        public static IReadOnlyList<EnchantmentDefinition> AllDefinitions => Definitions;

        public static bool TryGet(EnchantedBookKind kind, out EnchantmentDefinition definition)
        {
            return ByKind.TryGetValue(kind, out definition);
        }

        public static EnchantmentDefinition Get(EnchantedBookKind kind)
        {
            return ByKind.TryGetValue(kind, out EnchantmentDefinition definition)
                ? definition
                : Definitions[0];
        }

        public static int GetMaxLevel(EnchantedBookKind kind)
        {
            return Get(kind).MaxLevel;
        }

        public static IEnumerable<EnchantmentDefinition> GetEnchantTablePool()
        {
            return Definitions.Where(d => d.Rarity != EnchantmentRarityTier.Treasure);
        }

        public static IEnumerable<EnchantmentDefinition> GetEnchantTableCandidates(CardModel card)
        {
            return GetEnchantTablePool().Where(d => d.CanApplyTo(card));
        }

        public static bool IsRarityAllowedInOfferSlot(EnchantmentRarityTier rarity, int slotIndex1Based)
        {
            if (rarity == EnchantmentRarityTier.Treasure)
            {
                return false;
            }

            return slotIndex1Based switch
            {
                1 => rarity == EnchantmentRarityTier.Common,
                2 => rarity == EnchantmentRarityTier.Common || rarity == EnchantmentRarityTier.Uncommon,
                _ => rarity == EnchantmentRarityTier.Common
                     || rarity == EnchantmentRarityTier.Uncommon
                     || rarity == EnchantmentRarityTier.Rare
                     || rarity == EnchantmentRarityTier.Epic
            };
        }

        public static EnchantedBookKind RollRandomTreasure(Rng rng)
        {
            List<EnchantmentDefinition> pool = Definitions
                .Where(d => d.Rarity == EnchantmentRarityTier.Treasure)
                .ToList();

            if (pool.Count == 0)
            {
                pool = Definitions.Where(d => d.Rarity != EnchantmentRarityTier.Treasure).ToList();
            }

            return PickWeighted(pool, rng).Kind;
        }

        public static EnchantedBookKind RollRandomEliteBook(Rng rng)
        {
            // 精英池：可抽到所有附魔书（含 Treasure），让宝藏只在精英来源出现，
            // 同时精英也有概率掉落普通/稀有附魔书。
            List<EnchantmentDefinition> pool = Definitions.ToList();
            return PickWeighted(pool, rng).Kind;
        }

        public static EnchantmentDefinition PickWeighted(IReadOnlyList<EnchantmentDefinition> pool, Rng rng)
        {
            if (pool == null || pool.Count == 0)
            {
                return null;
            }

            int totalWeight = pool.Sum(d => d.Weight);
            if (totalWeight <= 0)
            {
                return pool[rng.NextInt(pool.Count)];
            }

            int roll = rng.NextInt(totalWeight);
            int acc = 0;
            foreach (EnchantmentDefinition d in pool)
            {
                acc += d.Weight;
                if (roll < acc)
                {
                    return d;
                }
            }

            return pool[pool.Count - 1];
        }
    }
}
