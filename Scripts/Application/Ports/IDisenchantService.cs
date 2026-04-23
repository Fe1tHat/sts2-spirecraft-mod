using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Use-case entry for grindstone disenchant flow.
    /// Phase 1: interface seam only, behavior remains in legacy UI flow.
    /// </summary>
    public interface IDisenchantService
    {
        Task<bool> ExecuteAsync(Player player);
    }
}
