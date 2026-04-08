using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.UI
{
    /// <summary>
    /// 在运行内全局 UI 上注入“背包”悬浮控件。
    /// </summary>
    [HarmonyPatch(typeof(NGlobalUi), nameof(NGlobalUi.Initialize))]
    public static class LapisBackpackPatch
    {
        [HarmonyPostfix]
        // Harmony 补丁入口：Postfix。
        private static void Postfix(NGlobalUi __instance, RunState runState)
        {
            if (__instance == null)
            {
                return;
            }

            if (__instance.FindChild("LapisBackpackWidget", recursive: true, owned: false) is LapisBackpackWidget)
            {
                return;
            }

            var widget = new LapisBackpackWidget();
            __instance.AddChild(widget);
        }
    }
}

