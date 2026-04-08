using FeltHat.Spirecraft.Scripts.Events;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using System;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.MapNodes
{
    internal static class EnchantNodeTestConfig
    {
        // 临时测试开关：默认关闭。需要时可在调试时手动改。true。
        internal static bool ForceAllMonsterRoomsToEnchantmentNode = false;
    }

    internal static class EnchantNodeEventRoutingState
    {
        internal static bool ForceNextEvent;
    }

    internal static class EnchantNodeRunStateHelper
    {
        // 获取数据：GetState。
        internal static RunState GetState(RunManager manager)
        {
            return manager?.DebugOnlyGetState();
        }
    }

    /// <summary>
    /// 入口标记：命中附魔节点时仅打标记并放行原流程。
    /// 避免在此处手动反射调用内部方法导致流程中断。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class EnchantNodeRunManagerEnterMapCoordPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // Harmony 补丁入口：Prefix。
        private static bool Prefix(RunManager __instance, MapCoord coord, ref Task __result)
        {
            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            if (runState == null)
            {
                EnchantNodeDebugLog.Write($"[EnterMapCoord] runState is null. coord=({coord.col},{coord.row})");
                return true;
            }

            bool isEnchantNode = EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, coord);
            string targetText = EnchantNodeRegistry.TryGetEnchantNodeCoord(runState.CurrentActIndex, out MapCoord target)
                ? $"({target.col},{target.row})"
                : "(none)";
            EnchantNodeDebugLog.Write($"[EnterMapCoord] act={runState.CurrentActIndex}, selected=({coord.col},{coord.row}), target={targetText}, hit={isEnchantNode}");

            if (!isEnchantNode)
            {
                return true;
            }

            EnchantNodeDebugLog.Write($"[EnterMapCoord] hit enchant node ({coord.col},{coord.row})");
            EnchantNodeEventRoutingState.ForceNextEvent = true;
            // 继续走原。EnterMapCoord，后续在 CreateRoom 阶段注入自定义事件。
            return true;
        }
    }

    /// <summary>
    /// 兜底入口：在 EnterMapCoordInternal 按坐标直接注。preFinishedRoom。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), "EnterMapCoordInternal", new Type[] { typeof(MapCoord), typeof(AbstractRoom), typeof(bool) })]
    public static class EnchantNodeRunManagerEnterMapCoordInternalPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // Harmony 补丁入口：Prefix。
        private static void Prefix(RunManager __instance, MapCoord coord, ref AbstractRoom preFinishedRoom)
        {
            if (preFinishedRoom != null)
            {
                EnchantNodeDebugLog.Write($"[EnterMapCoordInternal] preFinishedRoom already exists. coord=({coord.col},{coord.row})");
                return;
            }

            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            if (runState == null)
            {
                return;
            }

            bool isEnchantNode = EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, coord);
            EnchantNodeDebugLog.Write($"[EnterMapCoordInternal] act={runState.CurrentActIndex}, coord=({coord.col},{coord.row}), hit={isEnchantNode}");
            if (!isEnchantNode)
            {
                return;
            }

            preFinishedRoom = new EventRoom(ModelDb.Event<EnchantmentNode>());
            EnchantNodeEventRoutingState.ForceNextEvent = false;
            EnchantNodeDebugLog.Write($"[EnterMapCoordInternal] inject preFinished EnchantmentNode at ({coord.col},{coord.row})");
        }
    }

    /// <summary>
    /// 兜底：若仍走。EnterMapPointInternal，则强制。Ancient 并打标记。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapPointInternal))]
    public static class EnchantNodeRunManagerEnterMapPointInternalPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // Harmony 补丁入口：Prefix。
        private static void Prefix(RunManager __instance, ref MapPointType pointType, MapCoord? coord, ref AbstractRoom preFinishedRoom)
        {
            if (!coord.HasValue || preFinishedRoom != null)
            {
                if (coord.HasValue)
                {
                    EnchantNodeDebugLog.Write($"[EnterMapPointInternal] skip. coord=({coord.Value.col},{coord.Value.row}), preFinished={(preFinishedRoom != null)}");
                }
                return;
            }

            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            if (runState == null)
            {
                return;
            }

            bool isEnchantNode = EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, coord.Value);
            EnchantNodeDebugLog.Write($"[EnterMapPointInternal] act={runState.CurrentActIndex}, coord=({coord.Value.col},{coord.Value.row}), hit={isEnchantNode}, pointType={pointType}");
            if (!isEnchantNode)
            {
                return;
            }

            pointType = MapPointType.Ancient;
            EnchantNodeEventRoutingState.ForceNextEvent = true;
            EnchantNodeDebugLog.Write($"[EnterMapPointInternal] hit enchant node ({coord.Value.col},{coord.Value.row}), pointType->Ancient, flag=ON");
        }
    }

    /// <summary>
    /// 兜底：创建事件房间时注入自定义事件模型。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), "CreateRoom", new Type[] { typeof(RoomType), typeof(MapPointType), typeof(AbstractModel) })]
    public static class EnchantNodeRunManagerCreateRoomPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // 方法逻辑：ForceMonsterRoomToEnchantmentNodePrefix。
        private static bool ForceMonsterRoomToEnchantmentNodePrefix(RoomType roomType, MapPointType mapPointType, ref AbstractRoom __result)
        {
            if (!EnchantNodeTestConfig.ForceAllMonsterRoomsToEnchantmentNode)
            {
                return true;
            }

            if (roomType != RoomType.Monster)
            {
                return true;
            }

            __result = new EventRoom(ModelDb.Event<EnchantmentNode>());
            EnchantNodeEventRoutingState.ForceNextEvent = false;
            EnchantNodeDebugLog.Write($"[CreateRoom-ForceTest] Monster -> EnchantmentNode, mapPointType={mapPointType}");
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // Harmony 补丁入口：Prefix。
        private static bool Prefix(RunManager __instance, RoomType roomType, MapPointType mapPointType, ref AbstractModel model, ref AbstractRoom __result)
        {
            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            string coordText = (runState != null && runState.CurrentMapCoord.HasValue)
                ? $"({runState.CurrentMapCoord.Value.col},{runState.CurrentMapCoord.Value.row})"
                : "(none)";
            EnchantNodeDebugLog.Write($"[CreateRoom] called. roomType={roomType}, mapPointType={mapPointType}, forceFlag={EnchantNodeEventRoutingState.ForceNextEvent}, currentCoord={coordText}");

            // 最终兜底：命中坐标时直接返。EventRoom 并跳过原方法，防止后续逻辑覆盖模型。
            if (roomType == RoomType.Event && runState != null && runState.CurrentMapCoord.HasValue)
            {
                MapCoord current = runState.CurrentMapCoord.Value;
                if (EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, current))
                {
                    __result = new EventRoom(ModelDb.Event<EnchantmentNode>());
                    EnchantNodeEventRoutingState.ForceNextEvent = false;
                    EnchantNodeDebugLog.Write($"[CreateRoom] direct return EventRoom(EnchantmentNode) by coord hit at ({current.col},{current.row})");
                    return false;
                }
            }

            if (roomType != RoomType.Event)
            {
                return true;
            }

            if (!EnchantNodeEventRoutingState.ForceNextEvent)
            {
                return true;
            }

            __result = new EventRoom(ModelDb.Event<EnchantmentNode>());
            EnchantNodeEventRoutingState.ForceNextEvent = false;
            EnchantNodeDebugLog.Write($"[CreateRoom] return EventRoom(EnchantmentNode), mapPointType={mapPointType}, flag=OFF");
            return false;
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterRoom))]
    public static class EnchantNodeRunManagerEnterRoomPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        // Harmony 补丁入口：Prefix。
        private static void Prefix(RunManager __instance, ref AbstractRoom room)
        {
            if (room is EventRoom)
            {
                EnchantNodeDebugLog.Write("[EnterRoom-Prefix] room already EventRoom.");
                return;
            }

            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            if (runState == null || !runState.CurrentMapCoord.HasValue)
            {
                EnchantNodeDebugLog.Write("[EnterRoom-Prefix] runState/currentCoord missing.");
                return;
            }

            MapCoord coord = runState.CurrentMapCoord.Value;
            bool isEnchantNode = EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, coord);
            EnchantNodeDebugLog.Write($"[EnterRoom-Prefix] act={runState.CurrentActIndex}, currentCoord=({coord.col},{coord.row}), hit={isEnchantNode}, room={room.GetType().Name}");
            if (!isEnchantNode)
            {
                return;
            }

            room = new EventRoom(ModelDb.Event<EnchantmentNode>());
            EnchantNodeEventRoutingState.ForceNextEvent = false;
            EnchantNodeDebugLog.Write($"[EnterRoom-Prefix] replaced room with EnchantmentNode at ({coord.col},{coord.row})");
        }

        [HarmonyPostfix]
        // Harmony 补丁入口：Postfix。
        private static void Postfix(AbstractRoom room)
        {
            if (room is EventRoom)
            {
                return;
            }

            if (EnchantNodeEventRoutingState.ForceNextEvent)
            {
                EnchantNodeEventRoutingState.ForceNextEvent = false;
                EnchantNodeDebugLog.Write("[EnterRoom] cleared stale ForceNextEvent flag.");
            }
        }
    }
}

