using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace FeltHat.Spirecraft.Scripts
{
    [ModInitializer(nameof(Initialize))]
    public static class Initializer
    {
        // 方法逻辑：Initialize。
        public static void Initialize()
        {
            Harmony harmony = new Harmony("felthat.spirecraft.enchantments");
            harmony.PatchAll();

            Log.Info("FeltHat_Spirecraft - loaded.");
        }
    }
}

