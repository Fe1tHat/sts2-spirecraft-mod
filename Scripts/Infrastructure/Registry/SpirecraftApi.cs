using System.Collections.Generic;
using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.Shared.Contracts;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Registry
{
    /// <summary>
    /// Entry point for external mods to register/query enchantments.
    /// </summary>
    public sealed class SpirecraftApi : ISpirecraftApi
    {
        public static ISpirecraftApi Instance { get; } = new SpirecraftApi();

        private SpirecraftApi()
        {
        }

        public bool RegisterEnchantment(IExternalEnchantment enchantment)
        {
            return EnchantmentRegistry.RegisterExternal(enchantment);
        }

        public IEnumerable<EnchantmentDefinition> EnumerateEnchantments()
        {
            return EnchantmentRegistry.Enumerate();
        }

        public bool TryGetEnchantment(string enchantId, out EnchantmentDefinition definition)
        {
            return EnchantmentRegistry.TryGetByEnchantId(enchantId, out definition);
        }
    }
}

