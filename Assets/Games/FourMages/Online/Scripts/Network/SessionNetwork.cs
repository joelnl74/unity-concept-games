using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// What one session of the services may do with the connection: start it once, and stop it while no newer session
    /// has it. After a failed start the services start again by themselves at the next change in the party, just when
    /// the game has given up that session and tries a new one. Both would then fight over the same connection.
    /// </summary>
    public sealed class SessionNetwork : INetworkHandler
    {
        private readonly Func<NetworkConfiguration, CancellationToken, Task> start;
        private readonly Func<Task> stop;
        private bool hasStarted;
        private bool isReplaced;

        public SessionNetwork(Func<NetworkConfiguration, CancellationToken, Task> start, Func<Task> stop)
        {
            this.start = start;
            this.stop = stop;
        }

        public Task StartAsync(NetworkConfiguration configuration) => StartAsync(configuration, CancellationToken.None);

        public Task StartAsync(NetworkConfiguration configuration, CancellationToken cancel)
        {
            if (hasStarted || isReplaced)
            {
                return Task.FromException(new OnlineException(OnlineFault.NoAnswer));
            }
            hasStarted = true;
            return start(configuration, cancel);
        }

        public Task StopAsync() => isReplaced ? Task.CompletedTask : stop();

        /// <summary>A newer session has the connection from now on.</summary>
        public void Replace() => isReplaced = true;
    }
}
