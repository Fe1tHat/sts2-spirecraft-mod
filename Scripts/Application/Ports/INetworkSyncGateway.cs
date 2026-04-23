using System;
using System.Threading.Tasks;

namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Multiplayer execution seam:
    /// - singleplayer: execute locally
    /// - multiplayer future: send command to host-authoritative path
    /// </summary>
    public interface INetworkSyncGateway
    {
        bool IsMultiplayer { get; }
        bool IsHostAuthority { get; }

        Task<TResult> ExecuteOrDispatchAsync<TCommand, TResult>(
            TCommand command,
            Func<Task<TResult>> localExecutor);
    }
}

