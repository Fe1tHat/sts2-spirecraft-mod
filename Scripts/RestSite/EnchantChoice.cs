using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.Models;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    /// <summary>
    /// 休息处“附魔模式”的单个候选项。
    ///
    /// 为什么要单独建这个类型：
    /// 1) 后续可以给同一个附魔配置不同等级（例如 +1 / +2）。
    /// 2) UI 展示层不需要知道附魔池构建逻辑，只关心“有什么可选”。
    /// 3) 业务逻辑可读性更高，避免 Option 脚本里堆太多临时元组。
    /// </summary>
    public sealed class EnchantChoice
    {
        /// <summary>
        /// 本候选项对应的附魔模型（通常为 canonical model）。
        /// </summary>
        public EnchantmentModel Enchantment { get; }

        /// <summary>
        /// 本次应用附魔时叠加的等级。
        /// </summary>
        public int Amount { get; }

        /// <summary>
        /// 选择该附魔消耗的青金石数量。
        /// </summary>
        public int Cost { get; }

        public EnchantChoice(EnchantmentModel enchantment, int amount, int cost = 1)
        {
            Enchantment = enchantment;
            Amount = amount;
            Cost = cost;
        }

        /// <summary>
        /// 用于 UI 预览的附魔实例：
        /// - 保持原 canonical 模型不变
        /// - 将 Amount 写入克隆实例
        /// - 触发一次数值重算，让 DynamicDescription 的动态变量正确显示
        /// </summary>
        public EnchantmentModel BuildPreviewEnchantment()
        {
            EnchantmentModel preview = Enchantment.ToMutable();
            preview.Amount = Amount;
            preview.RecalculateValues();
            return preview;
        }
    }
}

