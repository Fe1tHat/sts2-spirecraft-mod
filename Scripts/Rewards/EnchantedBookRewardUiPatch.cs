using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.addons.mega_text;

namespace FeltHat.Spirecraft.Scripts.Rewards
{
    [HarmonyPatch(typeof(NRewardButton), "Reload")]
    public static class EnchantedBookRewardButtonLabelPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NRewardButton __instance)
        {
            if (__instance?.Reward is not EnchantedBookReward reward)
            {
                return;
            }

            MegaRichTextLabel label = Traverse.Create(__instance).Field("_label").GetValue<MegaRichTextLabel>();
            if (label == null)
            {
                return;
            }

            label.Text = EnchantedBookCatalog.GetRewardTitleText(reward.Kind, reward.Level);
        }
    }
}
