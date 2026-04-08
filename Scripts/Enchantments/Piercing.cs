using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;

namespace FeltHat.Spirecraft.Scripts.Enchantments
{
    /// <summary>
    /// 穿透（Piercing）
    /// 仅攻击牌可附魔，等级固定 1，不显示等级数字。
    /// 伤害结算前移除目标全部格挡，使本次伤害直接扣除生命值。
    /// </summary>
    public sealed class Piercing : EnchantmentModel
    {
        public override bool ShowAmount => false;
        public override bool HasExtraCardText => true;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        // 具体“无视格挡”由下方 Harmony 补丁完成：
        // 仅当来源卡牌带有 Piercing 时，把该次伤害 props 加上 Unblockable。
    }

    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
        new[]
        {
            typeof(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext),
            typeof(IEnumerable<Creature>),
            typeof(decimal),
            typeof(ValueProp),
            typeof(Creature),
            typeof(CardModel)
        })]
    internal static class PiercingDamagePropsPatch
    {
        private static void Prefix(CardModel cardSource, ref ValueProp props)
        {
            if (cardSource?.Enchantment is not Piercing)
            {
                return;
            }

            // 只作用于攻击伤害，不影响非攻击来源或无效伤害流。
            if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
            {
                return;
            }

            props |= ValueProp.Unblockable;
        }
    }
}
