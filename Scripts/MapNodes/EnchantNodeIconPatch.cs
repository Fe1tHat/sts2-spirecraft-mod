using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.MapNodes
{
    /// <summary>
    /// 替换地图节点图标：命中附魔节点时，使用模组自定义图标和描边图。
    /// </summary>
    [HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
    public static class EnchantNodeIconPatch
    {
        private static readonly string[] IconPaths =
        {
            "res://Assets/Images/UI/Map/enchant_node.png",
            "res://images/ui/map/enchant_node.png",
        };

        private static readonly string[] OutlinePaths =
        {
            "res://Assets/Images/UI/Map/enchant_node_outline.png",
            "res://images/ui/map/enchant_node_outline.png",
        };

        [HarmonyPostfix]
        // Harmony 补丁入口（Postfix）
        private static void Postfix(NNormalMapPoint __instance)
        {
            if (__instance?.Point == null)
            {
                return;
            }

            IRunState runState = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
            if (runState == null)
            {
                return;
            }

            if (!EnchantNodeRegistry.IsEnchantNode(runState.CurrentActIndex, __instance.Point.coord))
            {
                return;
            }

            TextureRect icon = Traverse.Create(__instance).Field("_icon").GetValue<TextureRect>();
            TextureRect outline = Traverse.Create(__instance).Field("_outline").GetValue<TextureRect>();
            if (icon == null || outline == null)
            {
                return;
            }

            Texture2D iconTexture = TryLoadFirstExisting(IconPaths);
            Texture2D outlineTexture = TryLoadFirstExisting(OutlinePaths);
            if (iconTexture != null)
            {
                icon.Texture = iconTexture;
            }
            if (outlineTexture != null)
            {
                outline.Texture = outlineTexture;
            }

            EnchantNodeDebugLog.Write(
                $"[IconPatch] act={runState.CurrentActIndex}, coord=({__instance.Point.coord.col},{__instance.Point.coord.row}), icon={(iconTexture != null)}, outline={(outlineTexture != null)}");
        }

        // 依次尝试加载可用资源路径
        private static Texture2D TryLoadFirstExisting(string[] paths)
        {
            foreach (string path in paths)
            {
                if (!ResourceLoader.Exists(path))
                {
                    continue;
                }

                Texture2D texture = ResourceLoader.Load<Texture2D>(path);
                if (texture != null)
                {
                    return texture;
                }
            }

            return null;
        }
    }
}

