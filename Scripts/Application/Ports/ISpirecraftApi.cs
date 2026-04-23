using System.Collections.Generic;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.Shared.Contracts;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Public API surface for third-party mods.
    /// </summary>
    public interface ISpirecraftApi
    {
        bool RegisterEnchantment(IExternalEnchantment enchantment);
        IEnumerable<EnchantmentDefinition> EnumerateEnchantments();
        bool TryGetEnchantment(string enchantId, out EnchantmentDefinition definition);
    }
}

