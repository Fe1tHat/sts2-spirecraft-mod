using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using FeltHat.Spirecraft.Scripts.Rewards;

namespace FeltHat.Spirecraft.Scripts.Shared.Contracts
{
    /// <summary>
    /// Contract for third-party enchantments that want to join Spirecraft pools.
    /// </summary>
    public interface IExternalEnchantment
    {
        string EnchantId { get; }
        string DisplayNameZh { get; }
        EnchantmentRarityTier Rarity { get; }
        IReadOnlySet<CardType> AllowedCardTypes { get; }
        int MinLevel { get; }
        int MaxLevel { get; }
        int Weight { get; }
        Func<EnchantmentModel> Factory { get; }
    }
}

