using FeltHat.Spirecraft.Scripts.Currency;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using FeltHat.Spirecraft.Scripts.UI;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    // 背包附魔按钮复用的流程类（不再由休息处直接注入）。
    public sealed class EnchantRestSiteOption : RestSiteOption
    {
        private CardModel _selectedCard;

        public override string OptionId => "SWEEPING_EDGE_ENCHANT";

        public override IEnumerable<string> AssetPaths => base.AssetPaths.Concat(NCardEnchantVfx.AssetPaths);

        public override LocString Description
        {
            get
            {
                return IsEnabled
                    ? new LocString("rest_site_ui", "OPTION_SWEEPING_EDGE_ENCHANT.description")
                    : new LocString("rest_site_ui", "OPTION_SWEEPING_EDGE_ENCHANT.descriptionDisabled");
            }
        }

        public EnchantRestSiteOption(Player owner)
            : base(owner)
        {
            IsEnabled = EnchantChoicePool.HasAnyEnchantableCard(owner);
        }

        public override async Task<bool> OnSelect()
        {
            EnchantTableChoiceResult result = await EnchantTableChoiceOverlay.PickAsync(Owner, LapisCurrency.Amount);
            if (result == null || result.Card == null || result.Choice == null)
            {
                return false;
            }

            _selectedCard = result.Card;
            EnchantChoice picked = result.Choice;

            if (!LapisCurrency.Spend(picked.Cost))
            {
                return false;
            }

            CardCmd.Enchant(picked.Enchantment.ToMutable(), _selectedCard, picked.Amount);
            EnchantChoicePool.ConsumeChoicesForCard(_selectedCard);
            return true;
        }

        public override Task DoLocalPostSelectVfx(CancellationToken ct = default)
        {
            if (_selectedCard == null)
            {
                return Task.CompletedTask;
            }

            NCardEnchantVfx vfx = NCardEnchantVfx.Create(_selectedCard);
            if (vfx != null)
            {
                NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(vfx);
            }

            return Task.CompletedTask;
        }
    }
}
