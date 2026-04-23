using System.Text.RegularExpressions;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Registry
{
    /// <summary>
    /// Compatibility guard for external registry API.
    /// </summary>
    public static class RegistryVersionGuard
    {
        public const int RegistryApiVersion = 1;

        // allow uppercase/lowercase letters, digits, underscore and dot.
        private static readonly Regex EnchantIdPattern = new Regex(
            "^[A-Za-z0-9_.]+$",
            RegexOptions.Compiled);

        public static bool IsValidEnchantId(string enchantId)
        {
            if (string.IsNullOrWhiteSpace(enchantId))
            {
                return false;
            }

            return EnchantIdPattern.IsMatch(enchantId);
        }
    }
}

