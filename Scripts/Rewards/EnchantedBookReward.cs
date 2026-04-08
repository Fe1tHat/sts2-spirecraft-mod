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
        private const string PrimaryIconPath = "res://images/ui/topbar/enchanted_book.png";
        private const string FallbackIconPath = "res://images/ui/topbar/enchantment_table.png";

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
            if (ResourceLoader.Exists(PrimaryIconPath))
            {
                texture = ResourceLoader.Load<Texture2D>(PrimaryIconPath);
            }
            else if (ResourceLoader.Exists(FallbackIconPath))
            {
                texture = ResourceLoader.Load<Texture2D>(FallbackIconPath);
            }
            else
            {
                texture = PreloadManager.Cache.GetCompressedTexture2D(FallbackIconPath);
            }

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
    }
}
