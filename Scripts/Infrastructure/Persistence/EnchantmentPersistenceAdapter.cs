using System;
using System.Text.Json.Serialization;
using FeltHat.Spirecraft.Scripts.Rewards;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Persistence
{
    /// <summary>
    /// Stable persistence adapter for enchant references.
    /// Canonical format is enchantId + level; legacy enum-kind field is read-only fallback.
    /// </summary>
    public static class EnchantmentPersistenceAdapter
    {
        public sealed class PersistedBookRef
        {
            public string EnchantId { get; set; } = string.Empty;
            public int Level { get; set; }

            // Legacy key: keep for backward-compat loading only.
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string LegacyKind { get; set; }
        }

        public static PersistedBookRef ToPersistedBookRef(EnchantedBookItem item)
        {
            EnchantmentDefinition definition = EnchantmentRegistry.Get(item.Kind);
            int level = ClampLevel(item.Level, definition.MinLevel, definition.MaxLevel);

            return new PersistedBookRef
            {
                EnchantId = definition.EnchantId,
                Level = level
            };
        }

        public static bool TryFromPersistedBookRef(PersistedBookRef data, out EnchantedBookItem item)
        {
            item = default;
            if (data == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(data.EnchantId)
                && EnchantmentRegistry.TryGetByEnchantId(data.EnchantId, out EnchantmentDefinition definition)
                && definition.Kind.HasValue)
            {
                int level = ClampLevel(data.Level, definition.MinLevel, definition.MaxLevel);
                item = new EnchantedBookItem(definition.Kind.Value, level);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(data.LegacyKind)
                && Enum.TryParse(data.LegacyKind, out EnchantedBookKind kind))
            {
                int max = EnchantedBookCatalog.GetMaxLevel(kind);
                int level = ClampLevel(data.Level, 1, max);
                item = new EnchantedBookItem(kind, level);
                return true;
            }

            return false;
        }

        private static int ClampLevel(int raw, int min, int max)
        {
            int minSafe = Math.Max(1, min);
            int maxSafe = Math.Max(minSafe, max);
            return Math.Max(minSafe, Math.Min(raw, maxSafe));
        }
    }
}
