using System.Collections.Generic;
using System.Linq;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.Shared.Contracts;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Registry
{
    /// <summary>
    /// Stores external enchantments and exposes them as internal definitions.
    /// </summary>
    public static class ExternalEnchantmentRegistry
    {
        private static readonly Dictionary<string, EnchantmentDefinition> ById = new();

        public static IReadOnlyList<EnchantmentDefinition> All => ById.Values.ToList();

        public static bool Register(IExternalEnchantment external)
        {
            if (external == null || !RegistryVersionGuard.IsValidEnchantId(external.EnchantId))
            {
                return false;
            }

            if (ById.ContainsKey(external.EnchantId))
            {
                return false;
            }

            var definition = new EnchantmentDefinition(
                enchantId: external.EnchantId,
                displayNameZh: external.DisplayNameZh,
                rarity: external.Rarity,
                allowedCardTypes: external.AllowedCardTypes,
                minLevel: external.MinLevel,
                maxLevel: external.MaxLevel,
                weight: external.Weight,
                factory: external.Factory,
                kind: null,
                isExternal: true);

            ById[external.EnchantId] = definition;
            return true;
        }

        public static bool TryGet(string enchantId, out EnchantmentDefinition definition)
        {
            return ById.TryGetValue(enchantId, out definition);
        }
    }
}

