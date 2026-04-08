using System;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    public enum EnchantedBookKind
    {
        SweepingEdge,
        BaneOfArthropods,
        Smite,
        FireAspect,
        Unbreaking,
        Looting,
        Infinity,
        Channeling,
        QuickCharge,
        Loyalty,
        Multishot,
        Knockback,
        Breach,
        Piercing,
        Impaling,
        FrostWalker,
        CurseOfVanishing
    }

    public static class EnchantedBookCatalog
    {
        private static readonly LocString StableFallbackLoc = new("gameplay_ui", "COMBAT_REWARD_HEADER_LOOT");

        public static EnchantedBookKind RollRandom(Rng rng)
        {
            return EnchantmentRegistry.RollRandomEliteBook(rng);
        }

        public static EnchantmentModel CreateEnchantmentModel(EnchantedBookKind kind)
        {
            return EnchantmentRegistry.Get(kind).CreateModel();
        }

        public static int GetMaxLevel(EnchantedBookKind kind)
        {
            return EnchantmentRegistry.GetMaxLevel(kind);
        }

        public static string GetTitleText(EnchantedBookKind kind)
        {
            return GetTitleText(kind, GetMaxLevel(kind));
        }

        public static string GetTitleText(EnchantedBookKind kind, int level)
        {
            int clamped = Math.Max(1, level);
            string name = EnchantmentRegistry.Get(kind).DisplayNameZh;
            return $"{name}附魔书 {ToRoman(clamped)}";
        }

        public static string GetRewardTitleText(EnchantedBookKind kind, int level)
        {
            int clamped = Math.Max(1, level);
            string name = EnchantmentRegistry.Get(kind).DisplayNameZh;
            return $"{name} {ToRoman(clamped)}";
        }

        public static string GetTooltipText(EnchantedBookKind kind)
        {
            return GetTooltipText(kind, GetMaxLevel(kind));
        }

        public static string GetTooltipText(EnchantedBookKind kind, int level)
        {
            int max = GetMaxLevel(kind);
            int clamped = Math.Max(1, Math.Min(level, max));
            try
            {
                EnchantmentModel preview = CreateEnchantmentModel(kind).ToMutable();
                preview.Amount = clamped;
                preview.RecalculateValues();

                string description = preview.DynamicDescription.GetFormattedText();
                string levelLine = $"等级：{ToRoman(clamped)}";
                return $"{levelLine}\n{description}";
            }
            catch
            {
                string name = EnchantmentRegistry.Get(kind).DisplayNameZh;
                return $"{name} {ToRoman(clamped)}";
            }
        }

        public static string GetDescriptionOnlyText(EnchantedBookKind kind, int level)
        {
            int max = GetMaxLevel(kind);
            int clamped = Math.Max(1, Math.Min(level, max));
            try
            {
                EnchantmentModel preview = CreateEnchantmentModel(kind).ToMutable();
                preview.Amount = clamped;
                preview.RecalculateValues();
                string text = preview.DynamicDescription.GetFormattedText() ?? string.Empty;
                return TrimTrailingPeriod(text);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string TrimTrailingPeriod(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string result = text.TrimEnd();
            while (result.Length > 0)
            {
                char c = result[^1];
                if (c == '。' || c == '.')
                {
                    result = result[..^1].TrimEnd();
                    continue;
                }

                break;
            }

            return result;
        }

        public static LocString GetTooltipTitleLoc(EnchantedBookKind kind, int level)
        {
            int max = GetMaxLevel(kind);
            int clamped = Math.Max(1, Math.Min(level, max));
            string name = EnchantmentRegistry.Get(kind).DisplayNameZh;

            if (LocString.Exists("enchantments", "ENCHANTED_BOOK_TOOLTIP_TITLE"))
            {
                LocString loc = new("enchantments", "ENCHANTED_BOOK_TOOLTIP_TITLE");
                loc.Add("Name", name);
                loc.Add("Level", ToRoman(clamped));
                return loc;
            }

            if (LocString.Exists("enchantments", CreateEnchantmentModel(kind).Id.Entry + ".title"))
            {
                return new LocString("enchantments", CreateEnchantmentModel(kind).Id.Entry + ".title");
            }

            return StableFallbackLoc;
        }

        public static LocString GetTooltipNameLoc(EnchantedBookKind kind)
        {
            string enchantmentTitleKey = CreateEnchantmentModel(kind).Id.Entry + ".title";
            if (LocString.Exists("enchantments", enchantmentTitleKey))
            {
                return new LocString("enchantments", enchantmentTitleKey);
            }

            return StableFallbackLoc;
        }

        public static LocString GetSafeRewardDescriptionLoc(EnchantedBookKind kind)
        {
            return StableFallbackLoc;
        }

        private static string ToRoman(int value)
        {
            return value switch
            {
                1 => "Ⅰ",
                2 => "Ⅱ",
                3 => "Ⅲ",
                4 => "Ⅳ",
                5 => "Ⅴ",
                6 => "Ⅵ",
                7 => "Ⅶ",
                8 => "Ⅷ",
                9 => "Ⅸ",
                10 => "Ⅹ",
                _ => value.ToString()
            };
        }
    }
}
