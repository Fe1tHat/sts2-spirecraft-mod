using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using System;

namespace FeltHat.Spirecraft.Scripts.MapNodes
{
    /// <summary>
    /// 新开局时重置附魔节点注册表，确保每局重新随机。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewSinglePlayer))]
    public static class EnchantNodeRunManagerSetUpNewSinglePlayerPatch
    {
        [HarmonyPrefix]
        // Harmony 补丁入口：Prefix。
        private static void Prefix()
        {
            EnchantNodeRegistry.Clear();
        }
    }

    /// <summary>
    /// 多人新开局同样重置（即使你暂时不做多人，这里也顺手补全）。
    /// </summary>
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewMultiPlayer))]
    public static class EnchantNodeRunManagerSetUpNewMultiPlayerPatch
    {
        [HarmonyPrefix]
        // Harmony 补丁入口：Prefix。
        private static void Prefix()
        {
            EnchantNodeRegistry.Clear();
        }
    }

    internal static class EnchantNodeMapPatchHelper
    {
        // 应用效果：Apply。
        internal static void Apply(IRunState runState, ActMap map, int actIndex, uint seed)
        {
            if (runState == null || map == null)
            {
                return;
            }

            EnchantNodeRegistry.RegisterSingleRandomMonsterNodeForAct(runState, map, actIndex, seed);
            EnchantNodeRegistry.MarkMapPointType(map, actIndex);
            EnchantNodeDebugLog.Write($"[MapPatchHelper] applied for act={actIndex}");
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyGeneratedMap))]
    public static class EnchantNodeHookModifyGeneratedMapPatch
    {
        [HarmonyPostfix]
        // Harmony 补丁入口：Postfix。
        private static void Postfix(IRunState runState, int actIndex, ref ActMap __result)
        {
            uint seed = runState?.Rng.Seed ?? 0;
            EnchantNodeMapPatchHelper.Apply(runState, __result, actIndex, seed);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyGeneratedMapLate))]
    public static class EnchantNodeHookModifyGeneratedMapLatePatch
    {
        [HarmonyPostfix]
        // Harmony 补丁入口：Postfix。
        private static void Postfix(IRunState runState, int actIndex, ref ActMap __result)
        {
            uint seed = runState?.Rng.Seed ?? 0;
            EnchantNodeMapPatchHelper.Apply(runState, __result, actIndex, seed);
        }
    }

    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap), new Type[] { typeof(ActMap), typeof(uint), typeof(bool) })]
    public static class EnchantNodeNMapScreenSetMapPatch
    {
        [HarmonyPrefix]
        // Harmony 补丁入口：Prefix。
        private static void Prefix(NMapScreen __instance, ActMap map, uint seed)
        {
            IRunState runState = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
            if (runState == null)
            {
                EnchantNodeDebugLog.Write("[NMapScreen.SetMap Prefix] runState is null.");
                return;
            }

            EnchantNodeMapPatchHelper.Apply(runState, map, runState.CurrentActIndex, seed);
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
    public static class EnchantNodeReloadOnLoadRunPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            EnchantNodeRegistry.ReloadCommittedFromDisk();
        }
    }
}

