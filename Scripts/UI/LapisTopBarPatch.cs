using FeltHat.Spirecraft.Scripts.Application.Coordinators;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.UI
{
    [HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
    public static class LapisTopBarPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NTopBar __instance, IRunState runState)
        {
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewSinglePlayer))]
    public static class LapisResetOnNewSinglePlayerRunPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            FloorCommitCoordinator.ResetForNewRun();
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewMultiPlayer))]
    public static class LapisResetOnNewMultiPlayerRunPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            FloorCommitCoordinator.ResetForNewRun();
        }
    }
}
