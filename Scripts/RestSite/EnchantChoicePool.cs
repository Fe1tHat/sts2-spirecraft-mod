using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FeltHat.Spirecraft.Scripts.Rewards;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    public static class EnchantChoicePool
    {
        private const int MaxOfferCount = 3;
        private const string RelativeSavePath = "saves/felthat_spirecraft_enchant_sequence.json";

        private static readonly Dictionary<EnchantCardBucket, CachedOffer> CachedChoicesByBucket = new();

        private static PersistedSequence _committed = new();
        private static int _pendingConsumed;
        private static bool _loaded;

        private enum EnchantCardBucket
        {
            Attack,
            Skill,
            ExhaustAttack,
            ExhaustSkill,
            Power,
            Other
        }

        private sealed class CachedOffer
        {
            public int SequenceIndex { get; set; }
            public List<EnchantChoice> Choices { get; set; } = new();
        }

        private sealed class PersistedSequence
        {
            public int GlobalIndex { get; set; }
        }

        public static List<EnchantmentModel> CreateFullPool()
        {
            return EnchantmentRegistry.GetEnchantTablePool()
                .Select(d => d.CreateModel())
                .ToList();
        }

        public static List<EnchantChoice> BuildRandomChoicesForCard(Player owner, CardModel card, int sequenceIndex)
        {
            List<EnchantmentDefinition> candidates = EnchantmentRegistry.GetEnchantTableCandidates(card).ToList();
            if (candidates.Count == 0)
            {
                return new List<EnchantChoice>();
            }

            EnchantCardBucket bucket = BuildCacheBucket(card);
            int seed = ComposeDeterministicSeed(owner, bucket, sequenceIndex);
            Random rng = new Random(seed);

            List<EnchantChoice> offers = new(MaxOfferCount);
            List<EnchantmentDefinition> selectedDefs = new();
            Dictionary<EnchantedBookKind, HashSet<int>> usedLevelsByKind = new();

            for (int slot = 1; slot <= MaxOfferCount; slot++)
            {
                List<EnchantmentDefinition> eligibleUnique = candidates
                    .Where(d => !selectedDefs.Any(s => s.Kind == d.Kind))
                    .Where(d => EnchantmentRegistry.IsRarityAllowedInOfferSlot(d.Rarity, slot))
                    .ToList();

                // 某档位按稀有度筛选后为空时，回退到当前卡可附魔的任意稀有度（不含宝藏）。
                if (eligibleUnique.Count == 0)
                {
                    eligibleUnique = candidates
                        .Where(d => !selectedDefs.Any(s => s.Kind == d.Kind))
                        .ToList();
                }

                if (eligibleUnique.Count == 0)
                {
                    continue;
                }

                EnchantmentDefinition picked = PickWeightedDeterministic(eligibleUnique, rng);
                selectedDefs.Add(picked);

                int level = RollLevelForSlot(rng, slot, picked.MinLevel, picked.MaxLevel);
                usedLevelsByKind[picked.Kind] = new HashSet<int> { level };
                offers.Add(new EnchantChoice(picked.CreateModel(), level, slot));
            }

            HashSet<int> occupiedSlots = offers.Select(o => o.Cost).ToHashSet();
            for (int slot = 1; slot <= MaxOfferCount; slot++)
            {
                if (occupiedSlots.Contains(slot))
                {
                    continue;
                }

                EnchantmentDefinition supplement = PickSupplementDefinition(selectedDefs, usedLevelsByKind, slot);
                if (supplement == null)
                {
                    continue;
                }

                int supplementLevel = PickSupplementLevel(supplement, usedLevelsByKind[supplement.Kind]);
                if (supplementLevel <= 0)
                {
                    continue;
                }

                usedLevelsByKind[supplement.Kind].Add(supplementLevel);
                offers.Add(new EnchantChoice(supplement.CreateModel(), supplementLevel, slot));
            }

            return offers;
        }

        public static List<EnchantChoice> GetOrCreateChoicesForCard(Player owner, CardModel card)
        {
            EnsureLoaded();
            EnchantCardBucket bucket = BuildCacheBucket(card);
            int sequenceIndex = GetVisibleSequenceIndex();

            if (CachedChoicesByBucket.TryGetValue(bucket, out CachedOffer cached)
                && cached.SequenceIndex == sequenceIndex
                && cached.Choices.All(choice => choice.Enchantment.CanEnchant(card)))
            {
                return CloneChoices(cached.Choices);
            }

            List<EnchantChoice> created = BuildRandomChoicesForCard(owner, card, sequenceIndex);
            CachedChoicesByBucket[bucket] = new CachedOffer
            {
                SequenceIndex = sequenceIndex,
                Choices = CloneChoices(created)
            };

            return CloneChoices(created);
        }

        public static void ConsumeChoicesForCard(CardModel card)
        {
            EnsureLoaded();
            _pendingConsumed += 1;
            // 全局索引推进后，所有类型候选都应刷新。
            CachedChoicesByBucket.Clear();
        }

        public static void ClearCachedChoices()
        {
            _loaded = true;
            _committed = new PersistedSequence();
            _pendingConsumed = 0;
            CachedChoicesByBucket.Clear();
            DeletePersisted();
        }

        public static void CommitPendingForNextFloor(MapCoord coord)
        {
            EnsureLoaded();
            if (_pendingConsumed <= 0)
            {
                return;
            }

            _committed.GlobalIndex = Math.Max(0, _committed.GlobalIndex + _pendingConsumed);
            _pendingConsumed = 0;
            CachedChoicesByBucket.Clear();
            PersistCommitted();
        }

        public static void ReloadCommittedFromDiskAndClearPending()
        {
            _pendingConsumed = 0;
            CachedChoicesByBucket.Clear();

            if (!_loaded)
            {
                LoadCommittedFromDisk();
            }
            else
            {
                TryReplaceCommittedFromDiskIfPresent();
            }
        }

        public static bool HasAnyEnchantableCard(Player owner)
        {
            return owner.Deck.Cards.Any(card => EnchantmentRegistry.GetEnchantTableCandidates(card).Any());
        }

        private static int RollLevelForSlot(Random rng, int slot, int minLevel, int maxLevel)
        {
            if (maxLevel <= minLevel)
            {
                return minLevel;
            }

            double roll = rng.NextDouble();
            double skewed = slot switch
            {
                1 => Math.Pow(roll, 3.0d),
                2 => roll,
                _ => 1d - Math.Pow(1d - roll, 3.0d)
            };

            int range = maxLevel - minLevel + 1;
            int offset = (int)Math.Floor(skewed * range);
            if (offset >= range)
            {
                offset = range - 1;
            }

            return minLevel + offset;
        }

        private static EnchantmentDefinition PickWeightedDeterministic(
            IReadOnlyList<EnchantmentDefinition> pool,
            Random rng)
        {
            if (pool == null || pool.Count == 0)
            {
                return null;
            }

            int totalWeight = pool.Sum(d => d.Weight);
            if (totalWeight <= 0)
            {
                return pool[rng.Next(pool.Count)];
            }

            int roll = rng.Next(totalWeight);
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

        private static EnchantmentDefinition PickSupplementDefinition(
            List<EnchantmentDefinition> selectedDefs,
            Dictionary<EnchantedBookKind, HashSet<int>> usedLevelsByKind,
            int slot)
        {
            return selectedDefs
                .Where(d => EnchantmentRegistry.IsRarityAllowedInOfferSlot(d.Rarity, slot))
                .Where(d => RemainingSupplementCount(d, usedLevelsByKind[d.Kind]) > 0)
                .OrderByDescending(d => RemainingSupplementCount(d, usedLevelsByKind[d.Kind]))
                .ThenByDescending(d => d.MaxLevel)
                .FirstOrDefault();
        }

        private static int RemainingSupplementCount(EnchantmentDefinition definition, HashSet<int> usedLevels)
        {
            int count = 0;
            for (int level = definition.MinLevel + 1; level <= definition.MaxLevel; level++)
            {
                if (!usedLevels.Contains(level))
                {
                    count++;
                }
            }

            return count;
        }

        private static int PickSupplementLevel(EnchantmentDefinition definition, HashSet<int> usedLevels)
        {
            for (int level = definition.MaxLevel; level > definition.MinLevel; level--)
            {
                if (!usedLevels.Contains(level))
                {
                    return level;
                }
            }

            return -1;
        }

        private static List<EnchantChoice> CloneChoices(List<EnchantChoice> source)
        {
            return source
                .Select(choice => new EnchantChoice(choice.Enchantment, choice.Amount, choice.Cost))
                .ToList();
        }

        private static EnchantCardBucket BuildCacheBucket(CardModel card)
        {
            bool hasExhaust = card.Keywords.Contains(CardKeyword.Exhaust);
            return card.Type switch
            {
                CardType.Attack => hasExhaust ? EnchantCardBucket.ExhaustAttack : EnchantCardBucket.Attack,
                CardType.Skill => hasExhaust ? EnchantCardBucket.ExhaustSkill : EnchantCardBucket.Skill,
                CardType.Power => EnchantCardBucket.Power,
                _ => EnchantCardBucket.Other
            };
        }

        private static int ComposeDeterministicSeed(Player owner, EnchantCardBucket bucket, int sequenceIndex)
        {
            uint runSeed = RunManager.Instance?.DebugOnlyGetState()?.Rng.Seed ?? 0u;
            unchecked
            {
                int seed = (int)runSeed;
                seed = (seed * 397) ^ ((int)bucket + 31);
                seed = (seed * 397) ^ (sequenceIndex + 131);
                return seed;
            }
        }

        private static int GetVisibleSequenceIndex()
        {
            return Math.Max(0, _committed.GlobalIndex + _pendingConsumed);
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            LoadCommittedFromDisk();
        }

        private static void LoadCommittedFromDisk()
        {
            _loaded = true;
            _committed = new PersistedSequence();

            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                PersistedSequence data = JsonSerializer.Deserialize<PersistedSequence>(File.ReadAllText(path));
                _committed = data ?? new PersistedSequence();
            }
            catch
            {
                _committed = new PersistedSequence();
            }
        }

        private static void TryReplaceCommittedFromDiskIfPresent()
        {
            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                PersistedSequence data = JsonSerializer.Deserialize<PersistedSequence>(File.ReadAllText(path));
                _committed = data ?? new PersistedSequence();
            }
            catch
            {
            }
        }

        private static void PersistCommitted()
        {
            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(path, JsonSerializer.Serialize(_committed));
            }
            catch
            {
            }
        }

        private static void DeletePersisted()
        {
            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch
            {
            }
        }

        private static string GetPersistPath()
        {
            try
            {
                return SaveManager.Instance.GetProfileScopedPath(RelativeSavePath);
            }
            catch
            {
                return string.Empty;
            }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class EnchantChoicePoolCommitOnEnterMapCoordPatch
    {
        [HarmonyPrefix]
        private static void Prefix(MapCoord coord)
        {
            EnchantChoicePool.CommitPendingForNextFloor(coord);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class EnchantChoicePoolReloadOnLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            EnchantChoicePool.ReloadCommittedFromDiskAndClearPending();
        }
    }
}
