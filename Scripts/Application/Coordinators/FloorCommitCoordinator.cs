using FeltHat.Spirecraft.Scripts.Infrastructure.Persistence;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.Application.Coordinators
{
    /// <summary>
    /// Single commit/reload coordinator for run-scoped pending state.
    /// </summary>
    public static class FloorCommitCoordinator
    {
        private static readonly ProfileRunStateStore Store = new ProfileRunStateStore();

        public static void CommitPendingForNextFloor(MapCoord coord)
        {
            Store.CommitPendingForNextFloor(coord);
        }

        public static void ReloadCommittedFromDiskAndClearPending()
        {
            Store.ReloadCommittedFromDiskAndClearPending();
        }

        public static void ResetForNewRun()
        {
            Store.ResetForNewRun();
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapCoord))]
    public static class FloorCommitCoordinatorEnterMapCoordPatch
    {
        [HarmonyPrefix]
        private static void Prefix(MapCoord coord)
        {
            FloorCommitCoordinator.CommitPendingForNextFloor(coord);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class FloorCommitCoordinatorLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            FloorCommitCoordinator.ReloadCommittedFromDiskAndClearPending();
        }
    }
}

