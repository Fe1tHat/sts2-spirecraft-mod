using HarmonyLib;
using FeltHat.Spirecraft.Scripts.UI;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using System.Collections.Generic;
using System.Linq;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    [HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.Generate))]
    public static class RestSiteOptionGeneratePatch
    {
        [HarmonyPostfix]
        private static void Postfix(Player player, List<RestSiteOption> __result)
        {
            if (__result.Any(option => option is MiningRestSiteOption))
            {
                return;
            }

            __result.Add(new MiningRestSiteOption(player));
        }
    }
}
