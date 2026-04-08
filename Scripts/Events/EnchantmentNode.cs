using FeltHat.Spirecraft.Scripts.UI;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Events
{
    public sealed class EnchantmentNode : EventModel
    {
        protected override IReadOnlyList<EventOption> GenerateInitialOptions()
        {
            List<EventOption> options = new List<EventOption>();

            if (!EnchantBackpackState.IsAnvilUnlocked)
            {
                options.Add(new EventOption(this, OnChooseUnlockAnvil, "ENCHANTMENT_NODE.pages.INITIAL.options.GET_ANVIL"));
            }

            if (!EnchantBackpackState.IsEnchantUnlocked)
            {
                options.Add(new EventOption(this, OnChooseUnlockBackpackEnchant, "ENCHANTMENT_NODE.pages.INITIAL.options.GET_RELIC"));
            }

            if (!EnchantBackpackState.IsGrindstoneUnlocked)
            {
                options.Add(new EventOption(this, OnChooseUnlockGrindstone, "ENCHANTMENT_NODE.pages.INITIAL.options.GET_GRINDSTONE"));
            }
            return options;
        }

        private Task OnChooseUnlockAnvil()
        {
            if (EnchantBackpackState.IsAnvilUnlocked)
            {
                SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.ALREADY_HAS_ANVIL.description"));
                return Task.CompletedTask;
            }

            EnchantBackpackState.UnlockAnvil();
            SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.GAIN_ANVIL.description"));
            return Task.CompletedTask;
        }

        private Task OnChooseUnlockBackpackEnchant()
        {
            if (EnchantBackpackState.IsEnchantUnlocked)
            {
                SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.ALREADY_HAS_RELIC.description"));
                return Task.CompletedTask;
            }

            EnchantBackpackState.UnlockEnchant();
            SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.GAIN_RELIC.description"));
            return Task.CompletedTask;
        }

        private Task OnChooseUnlockGrindstone()
        {
            if (EnchantBackpackState.IsGrindstoneUnlocked)
            {
                SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.ALREADY_HAS_GRINDSTONE.description"));
                return Task.CompletedTask;
            }

            EnchantBackpackState.UnlockGrindstone();
            SetEventFinished(L10NLookup("ENCHANTMENT_NODE.pages.GAIN_GRINDSTONE.description"));
            return Task.CompletedTask;
        }

    }
}
