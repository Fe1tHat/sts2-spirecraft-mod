using System;
using System.IO;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.UI
{
    // 背包功能解锁状态：与附魔书一致，下一层才真正提交并写盘。
    public static class EnchantBackpackState
    {
        private const string RelativeSavePath = "saves/felthat_spirecraft_backpack_unlocks.json";

        private static bool _committedEnchantUnlocked;
        private static bool _committedAnvilUnlocked;
        private static bool _committedGrindstoneUnlocked;

        private static bool _pendingEnchantUnlocked;
        private static bool _pendingAnvilUnlocked;
        private static bool _pendingGrindstoneUnlocked;

        private static bool _loaded;

        public static bool IsEnchantUnlocked
        {
            get
            {
                EnsureLoaded();
                return _committedEnchantUnlocked || _pendingEnchantUnlocked;
            }
        }

        public static bool IsAnvilUnlocked
        {
            get
            {
                EnsureLoaded();
                return _committedAnvilUnlocked || _pendingAnvilUnlocked;
            }
        }

        public static bool IsGrindstoneUnlocked
        {
            get
            {
                EnsureLoaded();
                return _committedGrindstoneUnlocked || _pendingGrindstoneUnlocked;
            }
        }

        public static event Action<bool> EnchantUnlockedChanged;
        public static event Action<bool> AnvilUnlockedChanged;
        public static event Action<bool> GrindstoneUnlockedChanged;

        public static void Reset()
        {
            _loaded = true;

            bool oldEnchant = IsComposite(_committedEnchantUnlocked, _pendingEnchantUnlocked);
            bool oldAnvil = IsComposite(_committedAnvilUnlocked, _pendingAnvilUnlocked);
            bool oldGrindstone = IsComposite(_committedGrindstoneUnlocked, _pendingGrindstoneUnlocked);

            _committedEnchantUnlocked = false;
            _committedAnvilUnlocked = false;
            _committedGrindstoneUnlocked = false;
            _pendingEnchantUnlocked = false;
            _pendingAnvilUnlocked = false;
            _pendingGrindstoneUnlocked = false;

            PersistCommitted();
            EmitIfChanged(oldEnchant, false, EnchantUnlockedChanged);
            EmitIfChanged(oldAnvil, false, AnvilUnlockedChanged);
            EmitIfChanged(oldGrindstone, false, GrindstoneUnlockedChanged);
        }

        public static void UnlockEnchant()
        {
            EnsureLoaded();
            bool old = IsComposite(_committedEnchantUnlocked, _pendingEnchantUnlocked);
            _pendingEnchantUnlocked = true;
            EmitIfChanged(old, IsComposite(_committedEnchantUnlocked, _pendingEnchantUnlocked), EnchantUnlockedChanged);
        }

        public static void UnlockAnvil()
        {
            EnsureLoaded();
            bool old = IsComposite(_committedAnvilUnlocked, _pendingAnvilUnlocked);
            _pendingAnvilUnlocked = true;
            EmitIfChanged(old, IsComposite(_committedAnvilUnlocked, _pendingAnvilUnlocked), AnvilUnlockedChanged);
        }

        public static void UnlockGrindstone()
        {
            EnsureLoaded();
            bool old = IsComposite(_committedGrindstoneUnlocked, _pendingGrindstoneUnlocked);
            _pendingGrindstoneUnlocked = true;
            EmitIfChanged(old, IsComposite(_committedGrindstoneUnlocked, _pendingGrindstoneUnlocked), GrindstoneUnlockedChanged);
        }

        public static void CommitPendingForNextFloor(MapCoord coord)
        {
            EnsureLoaded();
            bool changed = false;

            if (_pendingEnchantUnlocked)
            {
                changed |= !_committedEnchantUnlocked;
                _committedEnchantUnlocked = true;
                _pendingEnchantUnlocked = false;
            }

            if (_pendingAnvilUnlocked)
            {
                changed |= !_committedAnvilUnlocked;
                _committedAnvilUnlocked = true;
                _pendingAnvilUnlocked = false;
            }

            if (_pendingGrindstoneUnlocked)
            {
                changed |= !_committedGrindstoneUnlocked;
                _committedGrindstoneUnlocked = true;
                _pendingGrindstoneUnlocked = false;
            }

            if (changed)
            {
                PersistCommitted();
            }
        }

        public static void ReloadCommittedFromDiskAndClearPending()
        {
            bool oldEnchant = IsComposite(_committedEnchantUnlocked, _pendingEnchantUnlocked);
            bool oldAnvil = IsComposite(_committedAnvilUnlocked, _pendingAnvilUnlocked);
            bool oldGrindstone = IsComposite(_committedGrindstoneUnlocked, _pendingGrindstoneUnlocked);

            _pendingEnchantUnlocked = false;
            _pendingAnvilUnlocked = false;
            _pendingGrindstoneUnlocked = false;

            LoadCommittedFromDisk();

            bool newEnchant = IsComposite(_committedEnchantUnlocked, _pendingEnchantUnlocked);
            bool newAnvil = IsComposite(_committedAnvilUnlocked, _pendingAnvilUnlocked);
            bool newGrindstone = IsComposite(_committedGrindstoneUnlocked, _pendingGrindstoneUnlocked);

            EmitIfChanged(oldEnchant, newEnchant, EnchantUnlockedChanged);
            EmitIfChanged(oldAnvil, newAnvil, AnvilUnlockedChanged);
            EmitIfChanged(oldGrindstone, newGrindstone, GrindstoneUnlockedChanged);
        }

        private static bool IsComposite(bool committed, bool pending)
        {
            return committed || pending;
        }

        private static void EmitIfChanged(bool oldValue, bool newValue, Action<bool> changedEvent)
        {
            if (oldValue != newValue)
            {
                changedEvent?.Invoke(newValue);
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
            _loaded = true;
            _committedEnchantUnlocked = false;
            _committedAnvilUnlocked = false;
            _committedGrindstoneUnlocked = false;

            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                PersistedUnlocks data = JsonSerializer.Deserialize<PersistedUnlocks>(File.ReadAllText(path));
                if (data == null)
                {
                    return;
                }

                _committedEnchantUnlocked = data.EnchantUnlocked;
                _committedAnvilUnlocked = data.AnvilUnlocked;
                _committedGrindstoneUnlocked = data.GrindstoneUnlocked;
            }
            catch
            {
                _committedEnchantUnlocked = false;
                _committedAnvilUnlocked = false;
                _committedGrindstoneUnlocked = false;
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

                PersistedUnlocks data = new PersistedUnlocks
                {
                    EnchantUnlocked = _committedEnchantUnlocked,
                    AnvilUnlocked = _committedAnvilUnlocked,
                    GrindstoneUnlocked = _committedGrindstoneUnlocked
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
            return ProjectSettings.GlobalizePath("user://" + RelativeSavePath);
        }

        private sealed class PersistedUnlocks
        {
            public bool EnchantUnlocked { get; set; }
            public bool AnvilUnlocked { get; set; }
            public bool GrindstoneUnlocked { get; set; }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class EnchantBackpackStateCommitOnEnterMapCoordPatch
    {
        [HarmonyPrefix]
        private static void Prefix(MapCoord coord)
        {
            EnchantBackpackState.CommitPendingForNextFloor(coord);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class EnchantBackpackStateReloadOnLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            EnchantBackpackState.ReloadCommittedFromDiskAndClearPending();
        }
    }
}
