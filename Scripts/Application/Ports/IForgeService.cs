using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Use-case entry for anvil forge flow.
    /// Phase 1: interface seam only, behavior remains in legacy UI flow.
    /// </summary>
    public interface IForgeService
    {
        Task<bool> ExecuteAsync(Player player);
    }
}
