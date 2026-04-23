using System;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Application.Ports;
using FeltHat.Spirecraft.Scripts.Domain.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace FeltHat.Spirecraft.Scripts.Infrastructure.Multiplayer
{
    /// <summary>
    /// Phase 6 default gateway.
    /// Singleplayer stays local; multiplayer keeps local fallback until host-dispatch path is wired.
    /// </summary>
    public sealed class LocalNetworkSyncGateway : INetworkSyncGateway
    {
        public bool IsMultiplayer
        {
            get
            {
                NetGameType type = RunManager.Instance?.NetService?.Type ?? NetGameType.None;
                return type == NetGameType.Host || type == NetGameType.Client;
            }
        }

        public bool IsHostAuthority
        {
            get
            {
                NetGameType type = RunManager.Instance?.NetService?.Type ?? NetGameType.None;
                return type == NetGameType.Host || type == NetGameType.Singleplayer;
            }
        }

        public Task<TResult> ExecuteOrDispatchAsync<TCommand, TResult>(
            TCommand command,
            Func<Task<TResult>> localExecutor)
        {
            bool shouldExecuteLocal = RunOwnershipPolicy.ShouldExecuteLocally(IsMultiplayer, IsHostAuthority);
            if (!shouldExecuteLocal)
            {
                // TODO(phase6+): dispatch command to host authority via multiplayer sync API.
                // Temporary fallback keeps behavior unchanged during migration.
            }

            return localExecutor();
        }
    }
}

