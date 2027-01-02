using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Starts and stops the network manager for a session, and says why a host did not let somebody in.</summary>
    public sealed class SessionStarter
    {
        private readonly NetworkManager manager;
        private readonly float connectSeconds;
        private int failures;
        private SessionNetwork latest;

        /// <param name="failures">For a test: so many tries of a guest find no host.</param>
        public SessionStarter(NetworkManager manager, float connectSeconds, int failures)
        {
            this.failures = failures;
            this.manager = manager;
            this.connectSeconds = connectSeconds;
        }

        /// <summary>For one session. The one before it lets go of the connection.</summary>
        public SessionNetwork ForNewSession()
        {
            latest?.Replace();
            latest = new SessionNetwork(StartAsync, StopManagerAsync);
            return latest;
        }

        private Task StartAsync(NetworkConfiguration configuration, CancellationToken cancel)
        {
            if (manager == null)
            {
                throw new OperationCanceledException();
            }
            ((UnityTransport)manager.NetworkConfig.NetworkTransport).SetRelayServerData(configuration.RelayServerData);
            return StartAsync(configuration.Role == NetworkRole.Client, cancel);
        }

        /// <summary>Ends when the host runs, or when the guest has been let in.</summary>
        public async Task StartAsync(bool isGuest, CancellationToken cancel)
        {
            if (isGuest && failures > 0)
            {
                failures--;
                throw new OnlineException(OnlineFault.NoAnswer);
            }
            if (!(isGuest ? manager.StartClient() : manager.StartHost()))
            {
                throw new OnlineException(OnlineFault.Unknown);
            }
            float end = Time.realtimeSinceStartup + connectSeconds;
            while (isGuest && !manager.IsConnectedClient)
            {
                cancel.ThrowIfCancellationRequested();
                if (!manager.IsListening)
                {
                    throw new OnlineException(Enum.TryParse(manager.DisconnectReason, out OnlineFault fault) ? fault : OnlineFault.NoAnswer);
                }
                if (Time.realtimeSinceStartup > end)
                {
                    throw new OnlineException(OnlineFault.NoAnswer);
                }
                await Awaitable.NextFrameAsync();
                if (manager == null)
                {
                    throw new OperationCanceledException();
                }
            }
        }

        /// <summary>
        /// Stops, and lets go of the session. The services may still be busy connecting it in the background, and would
        /// otherwise open the connection while the player waits for the next try.
        /// </summary>
        public Task StopAsync()
        {
            latest?.Replace();
            latest = null;
            return StopManagerAsync();
        }

        private async Task StopManagerAsync()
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
