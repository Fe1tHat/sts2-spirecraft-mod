using FeltHat.Spirecraft.Scripts.Events;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.MapNodes
{
    internal static class EnchantNodeTestConfig
    {
        // Debug only: force every monster room into enchant event room.
        internal static bool ForceAllMonsterRoomsToEnchantmentNode = false;
    }

    internal static class EnchantNodeEventRoutingState
    {
        internal static bool ForceNextEvent;
    }

    internal static class EnchantNodeRunStateHelper
    {
        internal static RunState GetState(RunManager manager)
        {
            return manager?.DebugOnlyGetState();
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class EnchantNodeRunManagerEnterMapCoordPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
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

            if (isEnchantNode)
            {
                EnchantNodeEventRoutingState.ForceNextEvent = true;
                EnchantNodeDebugLog.Write($"[EnterMapCoord] hit enchant node ({coord.col},{coord.row}), flag=ON");
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(RunManager), "CreateRoom", new[] { typeof(RoomType), typeof(MapPointType), typeof(AbstractModel) })]
    public static class EnchantNodeRunManagerCreateRoomPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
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
        private static bool Prefix(RunManager __instance, RoomType roomType, MapPointType mapPointType, ref AbstractModel model, ref AbstractRoom __result)
        {
            RunState runState = EnchantNodeRunStateHelper.GetState(__instance);
            string coordText = (runState != null && runState.CurrentMapCoord.HasValue)
                ? $"({runState.CurrentMapCoord.Value.col},{runState.CurrentMapCoord.Value.row})"
                : "(none)";
            EnchantNodeDebugLog.Write($"[CreateRoom] called. roomType={roomType}, mapPointType={mapPointType}, forceFlag={EnchantNodeEventRoutingState.ForceNextEvent}, currentCoord={coordText}");

            // Coordinate-hit fallback: if current coord is enchant node, force event room directly.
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
