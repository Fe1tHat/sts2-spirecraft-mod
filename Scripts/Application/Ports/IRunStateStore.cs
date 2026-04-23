using FeltHat.Spirecraft.Scripts.Rewards;
using MegaCrit.Sts2.Core.Map;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Unified state access seam for lapis/books/tool unlocks/sequence state.
    /// Phase 1: interface only, no behavior migration yet.
    /// </summary>
    public interface IRunStateStore
    {
        int VisibleLapisAmount { get; }
        int VisibleBookCount { get; }

        bool TrySpendLapis(int amount);
        void AddPendingLapis(int amount);

        bool TryAddBook(EnchantedBookItem item);
        bool TryConsumeBook(EnchantedBookItem item);
        bool TryDiscardBookAt(int visibleIndex);

        void CommitPendingForNextFloor(MapCoord coord);
        void ReloadCommittedFromDiskAndClearPending();
        void ResetForNewRun();
    }
}
