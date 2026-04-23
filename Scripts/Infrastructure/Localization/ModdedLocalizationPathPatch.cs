using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using System.Collections.Generic;
using System.Linq;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Localization
{
    [HarmonyPatch(typeof(ModManager), nameof(ModManager.GetModdedLocTables))]
    internal static class ModdedLocalizationPathPatch
    {
        [HarmonyPostfix]
        private static void Postfix(string language, string file, ref IEnumerable<string> __result)
        {
            // Single source location:
            // res://Assets/Localization/<language>/<file>
            string assetsPath = $"res://Assets/Localization/{language}/{file}";

            var extra = new List<string>(1);
            if (ResourceLoader.Exists(assetsPath))
            {
                extra.Add(assetsPath);
            }

            if (extra.Count > 0)
            {
                __result = __result.Concat(extra);
            }
        }
    }
}
