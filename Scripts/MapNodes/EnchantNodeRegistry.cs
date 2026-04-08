using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace FeltHat.Spirecraft.Scripts.MapNodes
{
    /// <summary>
    /// 记录“附魔节点”在各幕地图中的单个坐标（ActIndex -> coord），并做持久化，
    /// 以保证重启游戏继续对局时节点位置不漂移。
    /// </summary>
    public static class EnchantNodeRegistry
    {
        private const string RelativeSavePath = "saves/felthat_spirecraft_enchant_nodes.json";

        private static readonly Dictionary<int, MapCoord> _coordByAct = new Dictionary<int, MapCoord>();
        private static bool _loaded;
        private static uint _persistedRunSeed;
        private static bool _hasPersistedRunSeed;

        private sealed class PersistedState
        {
            public uint? RunSeed { get; set; }
            public List<PersistedCoord> Coords { get; set; } = new List<PersistedCoord>();
        }

        private sealed class PersistedCoord
        {
            public int ActIndex { get; set; }
            public int Col { get; set; }
            public int Row { get; set; }
        }

        /// <summary>
        /// 新开局时清空缓存并删除持久化，避免不同局之间串状态。
        /// </summary>
        public static void Clear()
        {
            _loaded = true;
            _coordByAct.Clear();
            _persistedRunSeed = 0;
            _hasPersistedRunSeed = false;
            DeletePersisted();
        }

        // 方法逻辑：RegisterSingleRandomMonsterNodeForAct。
        public static void RegisterSingleRandomMonsterNodeForAct(IRunState runState, ActMap map, int actIndex, uint seed)
        {
            if (runState == null || map == null)
            {
                return;
            }

            EnsureLoaded();
            uint effectiveSeed = ResolveRunSeed(runState, seed);
            AlignStateWithRunSeed(effectiveSeed);

            // 同一幕只注册一次，避免在多次 Hook/SetMap 调用中反复改点导致坐标漂移。
            if (_coordByAct.TryGetValue(actIndex, out MapCoord existing))
            {
                MapPoint existingPoint = map.GetPoint(existing);
                if (existingPoint != null)
                {
                    EnchantNodeDebugLog.Write($"[RegisterSingleRandomMonsterNodeForAct] act={actIndex} reuse coord=({existing.col},{existing.row})");
                    return;
                }

                _coordByAct.Remove(actIndex);
                EnchantNodeDebugLog.Write($"[RegisterSingleRandomMonsterNodeForAct] act={actIndex} old coord invalid on rebuilt map, reroll.");
            }

            List<MapPoint> candidates = map
                .GetAllMapPoints()
                .Where(p => p.PointType == MapPointType.Monster)
                .OrderBy(p => p.coord.row)
                .ThenBy(p => p.coord.col)
                .ToList();

            if (candidates.Count == 0)
            {
                EnchantNodeDebugLog.Write($"[RegisterSingleRandomMonsterNodeForAct] no monster nodes. act={actIndex}");
                return;
            }

            int rngSeed = unchecked((int)effectiveSeed + actIndex * 7919 + 97);
            Random random = new Random(rngSeed);
            MapPoint picked = candidates[random.Next(candidates.Count)];
            _coordByAct[actIndex] = picked.coord;
            Persist();

            EnchantNodeDebugLog.Write($"[RegisterSingleRandomMonsterNodeForAct] act={actIndex}, coord=({picked.coord.col},{picked.coord.row}), candidates={candidates.Count}, seed={effectiveSeed}");
        }

        // 方法逻辑：MarkMapPointType。
        public static void MarkMapPointType(ActMap map, int actIndex)
        {
            if (map == null)
            {
                return;
            }

            EnsureLoaded();

            if (!_coordByAct.TryGetValue(actIndex, out MapCoord coord))
            {
                EnchantNodeDebugLog.Write($"[MarkMapPointType] act={actIndex} no registered coord.");
                return;
            }

            MapPoint point = map.GetPoint(coord);
            if (point == null)
            {
                EnchantNodeDebugLog.Write($"[MarkMapPointType] act={actIndex} coord missing on map.");
                return;
            }

            point.PointType = MapPointType.Unknown;
            EnchantNodeDebugLog.Write($"[MarkMapPointType] act={actIndex}, coord=({coord.col},{coord.row}) set to Unknown.");
        }

        // 条件判断：IsEnchantNode。
        public static bool IsEnchantNode(int actIndex, MapCoord coord)
        {
            EnsureLoaded();
            return _coordByAct.TryGetValue(actIndex, out MapCoord registered) && registered.Equals(coord);
        }

        // 尝试执行：TryGetEnchantNodeCoord。
        public static bool TryGetEnchantNodeCoord(int actIndex, out MapCoord coord)
        {
            EnsureLoaded();
            return _coordByAct.TryGetValue(actIndex, out coord);
        }

        public static void ReloadCommittedFromDisk()
        {
            _loaded = false;
            _coordByAct.Clear();
            _persistedRunSeed = 0;
            _hasPersistedRunSeed = false;
            EnsureLoaded();
        }

        private static uint ResolveRunSeed(IRunState runState, uint fallbackSeed)
        {
            uint runSeed = runState?.Rng.Seed ?? 0;
            return runSeed != 0 ? runSeed : fallbackSeed;
        }

        private static void AlignStateWithRunSeed(uint runSeed)
        {
            if (runSeed == 0)
            {
                return;
            }

            if (_hasPersistedRunSeed && _persistedRunSeed != runSeed)
            {
                _coordByAct.Clear();
                _persistedRunSeed = runSeed;
                _hasPersistedRunSeed = true;
                Persist();
                return;
            }

            if (!_hasPersistedRunSeed)
            {
                _persistedRunSeed = runSeed;
                _hasPersistedRunSeed = true;
                Persist();
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            LoadFromDisk();
        }

        private static void LoadFromDisk()
        {
            _loaded = true;
            _coordByAct.Clear();
            _persistedRunSeed = 0;
            _hasPersistedRunSeed = false;

            string path = GetPersistPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                PersistedState data = JsonSerializer.Deserialize<PersistedState>(File.ReadAllText(path));
                if (data == null)
                {
                    return;
                }

                if (data.RunSeed.HasValue && data.RunSeed.Value != 0)
                {
                    _persistedRunSeed = data.RunSeed.Value;
                    _hasPersistedRunSeed = true;
                }

                if (data.Coords != null)
                {
                    foreach (PersistedCoord c in data.Coords)
                    {
                        _coordByAct[c.ActIndex] = new MapCoord(c.Col, c.Row);
                    }
                }
            }
            catch
            {
                _coordByAct.Clear();
                _persistedRunSeed = 0;
                _hasPersistedRunSeed = false;
            }
        }

        private static void Persist()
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

                PersistedState data = new PersistedState
                {
                    RunSeed = _hasPersistedRunSeed ? _persistedRunSeed : null,
                    Coords = _coordByAct
                        .Select(kv => new PersistedCoord
                        {
                            ActIndex = kv.Key,
                            Col = kv.Value.col,
                            Row = kv.Value.row
                        })
                        .ToList()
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
    }
}
