using System;
using System.IO;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.Currency
{
    public static class LapisCurrency
    {
        private const string RelativeSavePath = "saves/felthat_spirecraft_lapis.json";

        private static int _committedAmount;
        private static int _pendingDelta;
        private static bool _loaded;

        public static int Amount
        {
            get
            {
                EnsureLoaded();
                return Math.Max(0, _committedAmount + _pendingDelta);
            }
        }

        public static event Action<int> AmountChanged;

        public static void Reset()
        {
            int old = _loaded ? Math.Max(0, _committedAmount + _pendingDelta) : 0;
            _loaded = true;
            _committedAmount = 0;
            _pendingDelta = 0;
            DeletePersisted();
            if (old != 0)
            {
                AmountChanged?.Invoke(0);
            }
        }

        // 立即设置并落盘：用于新开局初始化、调试修正等。
        public static void Set(int value)
        {
            EnsureLoaded();
            int old = Amount;
            int clamped = Math.Max(0, value);
            _committedAmount = clamped;
            _pendingDelta = 0;
            PersistCommitted();
            if (old != clamped)
            {
                AmountChanged?.Invoke(clamped);
            }
        }

        public static void Add(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            EnsureLoaded();
            int old = Amount;
            int target = Math.Max(0, old + delta);
            _pendingDelta = target - _committedAmount;
            if (old != target)
            {
                AmountChanged?.Invoke(target);
            }
        }

        public static bool Spend(int cost)
        {
            if (cost <= 0)
            {
                return true;
            }

            EnsureLoaded();
            int old = Amount;
            if (old < cost)
            {
                return false;
            }

            int target = old - cost;
            _pendingDelta = target - _committedAmount;
            if (old != target)
            {
                AmountChanged?.Invoke(target);
            }

            return true;
        }

        public static void CommitPendingForNextFloor(MapCoord coord)
        {
            EnsureLoaded();
            if (_pendingDelta == 0)
            {
                return;
            }

            _committedAmount = Math.Max(0, _committedAmount + _pendingDelta);
            _pendingDelta = 0;
            PersistCommitted();
        }

        public static void ReloadCommittedFromDiskAndClearPending()
        {
            int old = _loaded ? Math.Max(0, _committedAmount + _pendingDelta) : 0;
            _pendingDelta = 0;
            if (!_loaded)
            {
                LoadCommittedFromDisk();
            }
            else
            {
                TryReplaceCommittedFromDiskIfPresent();
            }
            int now = Math.Max(0, _committedAmount + _pendingDelta);
            if (old != now)
            {
                AmountChanged?.Invoke(now);
            }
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
            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path))
            {
                // 冷启动早期如果路径尚不可用，不标记 loaded，后续调用重试加载。
                return;
            }

            _loaded = true;
            _committedAmount = 0;

            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(path);

                PersistedLapis data = JsonSerializer.Deserialize<PersistedLapis>(json);
                if (data != null)
                {
                    _committedAmount = Math.Max(0, data.Amount);
                    return;
                }

                int legacy = JsonSerializer.Deserialize<int>(json);
                _committedAmount = Math.Max(0, legacy);
            }
            catch
            {
                _committedAmount = 0;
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
                string json = File.ReadAllText(path);
                PersistedLapis data = JsonSerializer.Deserialize<PersistedLapis>(json);
                if (data != null)
                {
                    _committedAmount = Math.Max(0, data.Amount);
                    return;
                }

                int legacy = JsonSerializer.Deserialize<int>(json);
                _committedAmount = Math.Max(0, legacy);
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

                PersistedLapis data = new PersistedLapis
                {
                    Amount = Math.Max(0, _committedAmount)
                };

                File.WriteAllText(path, JsonSerializer.Serialize(data));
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
                return ProjectSettings.GlobalizePath("user://" + RelativeSavePath);
            }
            catch
            {
                return string.Empty;
            }
        }


        private sealed class PersistedLapis
        {
            public int Amount { get; set; }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class LapisCurrencyCommitOnEnterMapCoordPatch
    {
        [HarmonyPrefix]
        private static void Prefix(MapCoord coord)
        {
            LapisCurrency.CommitPendingForNextFloor(coord);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class LapisCurrencyReloadOnLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            LapisCurrency.ReloadCommittedFromDiskAndClearPending();
        }
    }
}

