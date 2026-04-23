using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    public enum EnchantmentRarityTier
    {
        Common = 1,
        Uncommon = 2,
        Rare = 3,
        Epic = 4,
        Treasure = 5
    }

    public sealed class EnchantmentDefinition
    {
        public string EnchantId { get; }
        public EnchantedBookKind? Kind { get; }
        public bool SupportsBook => Kind.HasValue;
        public bool IsExternal { get; }
        public string DisplayNameZh { get; }
        public EnchantmentRarityTier Rarity { get; }
        public IReadOnlySet<CardType> AllowedCardTypes { get; }
        public int MinLevel { get; }
        public int MaxLevel { get; }
        public int Weight { get; }
        private Func<EnchantmentModel> Factory { get; }

        public EnchantmentDefinition(
            EnchantedBookKind kind,
            string enchantId,
            string displayNameZh,
            EnchantmentRarityTier rarity,
            IReadOnlySet<CardType> allowedCardTypes,
            int minLevel,
            int maxLevel,
            int weight,
            Func<EnchantmentModel> factory)
            : this(
                enchantId,
                displayNameZh,
                rarity,
                allowedCardTypes,
                minLevel,
                maxLevel,
                weight,
                factory,
                kind,
                isExternal: false)
        {
        }

        public EnchantmentDefinition(
            string enchantId,
            string displayNameZh,
            EnchantmentRarityTier rarity,
            IReadOnlySet<CardType> allowedCardTypes,
            int minLevel,
            int maxLevel,
            int weight,
            Func<EnchantmentModel> factory,
            EnchantedBookKind? kind = null,
            bool isExternal = false)
        {
            EnchantId = string.IsNullOrWhiteSpace(enchantId) ? "unknown.enchant" : enchantId;
            Kind = kind;
            IsExternal = isExternal;
            DisplayNameZh = displayNameZh;
            Rarity = rarity;
            AllowedCardTypes = allowedCardTypes;
            MinLevel = minLevel < 1 ? 1 : minLevel;
            MaxLevel = maxLevel < MinLevel ? MinLevel : maxLevel;
            Weight = weight < 1 ? 1 : weight;
            Factory = factory;
        }

        public EnchantmentModel CreateModel()
        {
            return Factory();
        }

        public bool CanApplyTo(CardModel card)
        {
            if (card == null || !AllowedCardTypes.Contains(card.Type))
            {
                return false;
            }

            return CreateModel().CanEnchant(card);
        }
    }
}
