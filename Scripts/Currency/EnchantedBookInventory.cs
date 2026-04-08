using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FeltHat.Spirecraft.Scripts.Rewards;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.Currency
{
    public static class EnchantedBookInventory
    {
        private const int CapacityValue = 3;
        private const string RelativeSavePath = "saves/felthat_spirecraft_enchanted_books.json";

        private static readonly List<EnchantedBookItem> _committedSlots = new List<EnchantedBookItem>(CapacityValue);
        private static readonly List<EnchantedBookItem> _pendingSlots = new List<EnchantedBookItem>(CapacityValue);
        private static readonly List<EnchantedBookItem> _pendingDiscardCommitted = new List<EnchantedBookItem>(CapacityValue);
        private static bool _loaded;

        public static int Capacity => CapacityValue;

        public static int Count
        {
            get
            {
                EnsureLoaded();
                return BuildVisibleCommittedWithBacking().Count + _pendingSlots.Count;
            }
        }

        public static bool IsFull => Count >= CapacityValue;

        public static IReadOnlyList<EnchantedBookItem> Slots
        {
            get
            {
                EnsureLoaded();

                List<EnchantedBookItem> merged = new List<EnchantedBookItem>(BuildVisibleCommittedWithBacking().Count + _pendingSlots.Count);
                merged.AddRange(BuildVisibleCommittedWithBacking().Select(e => e.Item));
                merged.AddRange(_pendingSlots);
                return merged;
            }
        }

        public static event Action Changed;

        public static void Reset()
        {
            _loaded = true;
            _committedSlots.Clear();
            _pendingSlots.Clear();
            _pendingDiscardCommitted.Clear();
            DeletePersistedCommitted();
            Changed?.Invoke();
        }

        public static bool TryAdd(EnchantedBookKind kind)
        {
            return TryAdd(kind, EnchantedBookCatalog.GetMaxLevel(kind));
        }

        public static bool TryAdd(EnchantedBookKind kind, int level)
        {
            EnsureLoaded();
            if (IsFull)
            {
                return false;
            }

            int maxLevel = EnchantedBookCatalog.GetMaxLevel(kind);
            int clamped = Math.Max(1, Math.Min(level, maxLevel));
            _pendingSlots.Add(new EnchantedBookItem(kind, clamped));
            Changed?.Invoke();
            return true;
        }

        public static bool TryConsume(EnchantedBookItem item)
        {
            EnsureLoaded();

            for (int i = 0; i < _pendingSlots.Count; i++)
            {
                EnchantedBookItem it = _pendingSlots[i];
                if (it.Kind == item.Kind && it.Level == item.Level)
                {
                    _pendingSlots.RemoveAt(i);
                    Changed?.Invoke();
                    return true;
                }
            }

            List<(int BackingIndex, EnchantedBookItem Item)> visibleCommitted = BuildVisibleCommittedWithBacking();
            for (int i = 0; i < visibleCommitted.Count; i++)
            {
                EnchantedBookItem it = visibleCommitted[i].Item;
                if (it.Kind == item.Kind && it.Level == item.Level)
                {
                    // 与“主动丢弃”一致：当层仅做临时扣减，下一层再真正提交并写盘。
                    _pendingDiscardCommitted.Add(it);
                    Changed?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public static bool TryDiscardAt(int index)
        {
            EnsureLoaded();

            List<(int BackingIndex, EnchantedBookItem Item)> visibleCommitted = BuildVisibleCommittedWithBacking();
            int committedCount = visibleCommitted.Count;
            int total = committedCount + _pendingSlots.Count;
            if (index < 0 || index >= total)
            {
                return false;
            }

            if (index < committedCount)
            {
                _pendingDiscardCommitted.Add(visibleCommitted[index].Item);
            }
            else
            {
                _pendingSlots.RemoveAt(index - committedCount);
            }

            Changed?.Invoke();
            return true;
        }

        public static void CommitPendingForNextFloor(MapCoord coord)
        {
            EnsureLoaded();
            if (_pendingSlots.Count == 0 && _pendingDiscardCommitted.Count == 0)
            {
                return;
            }

            if (_pendingDiscardCommitted.Count > 0)
            {
                foreach (EnchantedBookItem discard in _pendingDiscardCommitted)
                {
                    int idx = _committedSlots.FindIndex(it => it.Kind == discard.Kind && it.Level == discard.Level);
                    if (idx >= 0)
                    {
                        _committedSlots.RemoveAt(idx);
                    }
                }
            }

            int free = CapacityValue - _committedSlots.Count;
            if (free > 0 && _pendingSlots.Count > 0)
            {
                _committedSlots.AddRange(_pendingSlots.Take(free));
            }

            _pendingSlots.Clear();
            _pendingDiscardCommitted.Clear();
            PersistCommitted();
            Changed?.Invoke();
        }

        public static void ReloadCommittedFromDiskAndClearPending()
        {
            _pendingSlots.Clear();
            _pendingDiscardCommitted.Clear();
            LoadCommittedFromDisk();
            Changed?.Invoke();
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            LoadCommittedFromDisk();
        }

        private static List<(int BackingIndex, EnchantedBookItem Item)> BuildVisibleCommittedWithBacking()
        {
            Dictionary<(EnchantedBookKind Kind, int Level), int> discardBudget = new Dictionary<(EnchantedBookKind Kind, int Level), int>();
            foreach (EnchantedBookItem item in _pendingDiscardCommitted)
            {
                var key = (item.Kind, item.Level);
                if (!discardBudget.TryGetValue(key, out int count))
                {
                    count = 0;
                }

                discardBudget[key] = count + 1;
            }

            List<(int BackingIndex, EnchantedBookItem Item)> visible = new List<(int BackingIndex, EnchantedBookItem Item)>(_committedSlots.Count);
            for (int i = 0; i < _committedSlots.Count; i++)
            {
                EnchantedBookItem item = _committedSlots[i];
                var key = (item.Kind, item.Level);
                if (discardBudget.TryGetValue(key, out int remain) && remain > 0)
                {
                    discardBudget[key] = remain - 1;
                    continue;
                }

                visible.Add((i, item));
            }

            return visible;
        }

        private static void LoadCommittedFromDisk()
        {
            _loaded = true;
            _committedSlots.Clear();

            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(path);

                List<PersistedBookItem> data = JsonSerializer.Deserialize<List<PersistedBookItem>>(json);
                if (data != null)
                {
                    foreach (PersistedBookItem item in data)
                    {
                        if (!Enum.TryParse(item.Kind, out EnchantedBookKind kind))
                        {
                            continue;
                        }

                        int max = EnchantedBookCatalog.GetMaxLevel(kind);
                        int level = Math.Max(1, Math.Min(item.Level, max));
                        _committedSlots.Add(new EnchantedBookItem(kind, level));
                        if (_committedSlots.Count >= CapacityValue)
                        {
                            break;
                        }
                    }

                    return;
                }

                List<string> oldData = JsonSerializer.Deserialize<List<string>>(json);
                if (oldData != null)
                {
                    foreach (string s in oldData)
                    {
                        if (!Enum.TryParse(s, out EnchantedBookKind kind))
                        {
                            continue;
                        }

                        _committedSlots.Add(new EnchantedBookItem(kind, EnchantedBookCatalog.GetMaxLevel(kind)));
                        if (_committedSlots.Count >= CapacityValue)
                        {
                            break;
                        }
                    }
                }
            }
            catch
            {
                _committedSlots.Clear();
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

                List<PersistedBookItem> data = _committedSlots
                    .Select(item => new PersistedBookItem { Kind = item.Kind.ToString(), Level = item.Level })
                    .ToList();

                string json = JsonSerializer.Serialize(data);
                File.WriteAllText(path, json);
            }
            catch
            {
            }
        }

        private static void DeletePersistedCommitted()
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
            return ProjectSettings.GlobalizePath("user://" + RelativeSavePath);
        }

        private sealed class PersistedBookItem
        {
            public string Kind { get; set; } = string.Empty;
            public int Level { get; set; }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class EnchantedBookInventoryCommitOnEnterMapCoordPatch
    {
        [HarmonyPrefix]
        private static void Prefix(MapCoord coord)
        {
            EnchantedBookInventory.CommitPendingForNextFloor(coord);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class EnchantedBookInventoryReloadOnLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            EnchantedBookInventory.ReloadCommittedFromDiskAndClearPending();
        }
    }
}
