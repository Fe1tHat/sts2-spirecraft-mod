using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using System;
using Godot;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Assets
{
    [HarmonyPatch(typeof(ImageHelper), nameof(ImageHelper.GetImagePath))]
    internal static class ImagePathRedirectPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string innerPath, ref string __result)
        {
            if (string.IsNullOrWhiteSpace(innerPath))
            {
                return true;
            }

            string key = innerPath.Replace('\\', '/').TrimStart('/').ToLowerInvariant();

            if (key == "ui/rest_site/option_spcraft_mining.png")
            {
                __result = "res://Assets/Images/UI/RestSite/option_spcraft_mining.png";
                return false;
            }

            if (key == "events/enchantment_node.png")
            {
                __result = "res://Assets/Images/Events/enchantment_node.png";
                return false;
            }

            // Rule-based redirects so future assets do not require one-by-one code changes.
            if (TryRedirectByPrefix(key, "enchantments/", "res://Assets/Images/Enchantments/", out string enchantPath))
            {
                __result = enchantPath;
                return false;
            }

            if (TryRedirectByPrefix(key, "powers/", "res://Assets/Images/Powers/", out string powerPath))
            {
                __result = powerPath;
                return false;
            }

            // Power small icons resolve from atlas sprite resources by default:
            // atlases/power_atlas.sprites/<id>.tres
            // Redirect to our PNG if present.
            if (TryRedirectPowerAtlasSprite(key, out string powerAtlasRedirect))
            {
                __result = powerAtlasRedirect;
                return false;
            }

            return true;
        }

        private static bool TryRedirectByPrefix(string normalizedInnerPath, string legacyPrefix, string assetsPrefix, out string redirectedPath)
        {
            redirectedPath = string.Empty;
            if (!normalizedInnerPath.StartsWith(legacyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string fileName = normalizedInnerPath.Substring(legacyPrefix.Length);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            string candidate = assetsPrefix + fileName;
            if (!ResourceLoader.Exists(candidate))
            {
                return false;
            }

            redirectedPath = candidate;
            return true;
        }

        private static bool TryRedirectPowerAtlasSprite(string normalizedInnerPath, out string redirectedPath)
        {
            redirectedPath = string.Empty;
            const string prefix = "atlases/power_atlas.sprites/";
            if (!normalizedInnerPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string file = normalizedInnerPath.Substring(prefix.Length);
            if (!file.EndsWith(".tres", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string id = file.Substring(0, file.Length - ".tres".Length);
            if (string.IsNullOrWhiteSpace(id))
            {
                return false;
            }

            string candidate = $"res://Assets/Images/Powers/{id}.png";
            if (!ResourceLoader.Exists(candidate))
            {
                return false;
            }

            redirectedPath = candidate;
            return true;
        }
    }
}
