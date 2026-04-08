using FeltHat.Spirecraft.Scripts.RestSite;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using System.Collections.Generic;
using System.Linq;

namespace FeltHat.Spirecraft.Scripts.Relics
{
    /// <summary>
    /// 附魔台（Enchantment Table）。
    /// 持有该遗物时，在休息处增加“附魔”选项。
    /// </summary>
    public sealed class EnchantmentTable : RelicModel
    {
        public override RelicRarity Rarity => RelicRarity.Event;

        // 尝试执行：TryModifyRestSiteOptions。
        public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
        {
            // 仅对遗物拥有者生效。
            if (player != Owner)
            {
                return false;
            }

            // 避免重复添加同一按钮（兼容其他 patch 或多次调用）。
            if (options.Any(o => o.OptionId == "SWEEPING_EDGE_ENCHANT"))
            {
                return false;
            }

            options.Add(new EnchantRestSiteOption(player));
            return true;
        }
    }
}

