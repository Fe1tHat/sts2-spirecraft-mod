using FeltHat.Spirecraft.Scripts.Currency;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    public sealed class MiningRestSiteOption : RestSiteOption
    {
        private const int MiningRewardLapis = 3;

        public override string OptionId => "SPCRAFT_MINING";

        public override IEnumerable<string> AssetPaths => base.AssetPaths;

        public override LocString Description
        {
            get
            {
                return IsEnabled
                    ? new LocString("rest_site_ui", "OPTION_SPCRAFT_MINING.description")
                    : new LocString("rest_site_ui", "OPTION_SPCRAFT_MINING.descriptionDisabled");
            }
        }

        public MiningRestSiteOption(Player owner)
            : base(owner)
        {
            IsEnabled = true;
        }

        public override Task<bool> OnSelect()
        {
            LapisCurrency.Add(MiningRewardLapis);
            return Task.FromResult(true);
        }

        public override Task DoLocalPostSelectVfx(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }
}
