using System.Collections.Generic;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Currency;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    public sealed class EnchantedBookReward : Reward
    {
        private const string PrimaryIconPath = "res://Assets/Images/UI/Topbar/enchanted_book.png";
        private const string PrimaryIconLegacyPath = "res://images/ui/topbar/enchanted_book.png";
        private const string FallbackIconPath = "res://Assets/Images/UI/Topbar/enchantment_table.png";
        private const string FallbackIconLegacyPath = "res://images/ui/topbar/enchantment_table.png";

        private readonly EnchantedBookKind _kind;
        private readonly int _level;

        public EnchantedBookKind Kind => _kind;
        public int Level => _level;

        protected override RewardType RewardType => RewardType.Gold;
        public override int RewardsSetIndex => 2;
        public override LocString Description => EnchantedBookCatalog.GetSafeRewardDescriptionLoc(_kind);
        public override bool IsPopulated => true;
        protected override string IconPath => PrimaryIconPath;

        protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [
            new HoverTip(
                EnchantedBookCatalog.GetTooltipNameLoc(_kind),
                EnchantedBookCatalog.GetTooltipText(_kind, _level))
        ];

        public EnchantedBookReward(Player player, EnchantedBookKind kind, int level)
            : base(player)
        {
            _kind = kind;
            _level = level;
        }

        public override Task Populate()
        {
            return Task.CompletedTask;
        }

        public override Control CreateIcon()
        {
            Texture2D texture = null;
            texture = TryLoadTexture(PrimaryIconPath, PrimaryIconLegacyPath)
                ?? TryLoadTexture(FallbackIconPath, FallbackIconLegacyPath)
                ?? PreloadManager.Cache.GetCompressedTexture2D(FallbackIconLegacyPath);

            TextureRect rect = new TextureRect
            {
                Texture = texture
            };
            rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            return rect;
        }

        protected override Task<bool> OnSelect()
        {
            if (!EnchantedBookInventory.TryAdd(_kind, _level))
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(true);
        }

        public override void MarkContentAsSeen()
        {
        }

        private static Texture2D TryLoadTexture(params string[] paths)
        {
            if (paths == null)
            {
                return null;
            }

            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path))
                {
                    continue;
                }

                Texture2D tex = ResourceLoader.Load<Texture2D>(path);
                if (tex != null)
                {
                    return tex;
                }
            }

            return null;
        }
    }
}

