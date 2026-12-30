using System;
using System.Threading;
using System.Threading.Tasks;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Orangutan.Playtest
{
    /// <summary>
    /// Starts and stops the network manager of the room for a session. The one that comes with the package waits until a guest has
    /// loaded the whole town, says nothing about a refusal, and fails when the manager is gone already.
    /// </summary>
    internal sealed class SessionLink : INetworkHandler
    {
        private readonly NetworkManager manager;
        private readonly CoopSession coop;
        private readonly float connectSeconds;

        public SessionLink(NetworkManager manager, CoopSession coop, float connectSeconds)
        {
            this.manager = manager;
            this.coop = coop;
            this.connectSeconds = connectSeconds;
        }

        public Task StartAsync(NetworkConfiguration configuration) => StartAsync(configuration, CancellationToken.None);

        public async Task StartAsync(NetworkConfiguration configuration, CancellationToken cancel)
        {
            if (manager == null)
            {
                throw new OperationCanceledException();
            }
            coop.Prepare();
            ((UnityTransport)manager.NetworkConfig.NetworkTransport).SetRelayServerData(configuration.RelayServerData);
            bool isGuest = configuration.Role == NetworkRole.Client;
            if (!(isGuest ? manager.StartClient() : manager.StartHost()))
            {
                throw new PrivateGameException(PrivateGameProblem.Unknown);
            }
            if (isGuest)
            {
                await LetInAsync(cancel);
            }
        }

        private async Task LetInAsync(CancellationToken cancel)
        {
            float end = Time.realtimeSinceStartup + connectSeconds;
            while (!manager.IsConnectedClient && coop.Phase == PlayerPhase.Room)
            {
                cancel.ThrowIfCancellationRequested();
                if (!manager.IsListening)
                {
                    throw new PrivateGameException(WhyNot(coop.WhyRefused, manager.DisconnectEvent));
                }
                if (Time.realtimeSinceStartup > end)
                {
                    throw new PrivateGameException(PrivateGameProblem.NoAnswer);
                }
                await Awaitable.NextFrameAsync();
                if (manager == null)
                {
                    throw new OperationCanceledException();
                }
            }
        }

        /// <summary>A host that shuts the door without a word compared the settings of both games and found them different.</summary>
        public static PrivateGameProblem WhyNot(string refusal, NetworkTransport.DisconnectEvents how)
        {
            return refusal == CoopSession.FullMessage ? PrivateGameProblem.Full :
                refusal == CoopSession.OtherVersionMessage || how == NetworkTransport.DisconnectEvents.ClosedByRemote ? PrivateGameProblem.OtherVersion :
                PrivateGameProblem.NoAnswer;
        }

        public async Task StopAsync()
        {
            if (manager != null && manager.IsListening && !manager.ShutdownInProgress)
            {
                manager.Shutdown();
            }
            while (manager != null && (manager.IsListening || manager.ShutdownInProgress))
            {
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
