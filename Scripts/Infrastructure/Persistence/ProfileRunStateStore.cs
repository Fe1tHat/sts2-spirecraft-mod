using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.Currency;
using FeltHat.Spirecraft.Scripts.RestSite;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.UI;
using MegaCrit.Sts2.Core.Map;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Persistence
{
    /// <summary>
    /// Phase 3 unified run-state facade.
    /// Keeps legacy storages intact, but centralizes read/write/commit/reload entry points.
    /// </summary>
    public sealed class ProfileRunStateStore : IRunStateStore
    {
        public int VisibleLapisAmount => LapisCurrency.Amount;

        public int VisibleBookCount => EnchantedBookInventory.Count;

        public bool TrySpendLapis(int amount)
        {
            return LapisCurrency.Spend(amount);
        }

        public void AddPendingLapis(int amount)
        {
            LapisCurrency.Add(amount);
        }

        public bool TryAddBook(EnchantedBookItem item)
        {
            return EnchantedBookInventory.TryAdd(item.Kind, item.Level);
        }

        public bool TryConsumeBook(EnchantedBookItem item)
        {
            return EnchantedBookInventory.TryConsume(item);
        }

        public bool TryDiscardBookAt(int visibleIndex)
        {
            return EnchantedBookInventory.TryDiscardAt(visibleIndex);
        }

        public void CommitPendingForNextFloor(MapCoord coord)
        {
            LapisCurrency.CommitPendingForNextFloor(coord);
            EnchantedBookInventory.CommitPendingForNextFloor(coord);
            EnchantBackpackState.CommitPendingForNextFloor(coord);
            EnchantChoicePool.CommitPendingForNextFloor(coord);
        }

        public void ReloadCommittedFromDiskAndClearPending()
        {
            LapisCurrency.ReloadCommittedFromDiskAndClearPending();
            EnchantedBookInventory.ReloadCommittedFromDiskAndClearPending();
            EnchantBackpackState.ReloadCommittedFromDiskAndClearPending();
            EnchantChoicePool.ReloadCommittedFromDiskAndClearPending();
        }

        public void ResetForNewRun()
        {
            LapisCurrency.Set(0);
            EnchantedBookInventory.Reset();
            EnchantBackpackState.Reset();
            EnchantChoicePool.ClearCachedChoices();
        }
    }
}

