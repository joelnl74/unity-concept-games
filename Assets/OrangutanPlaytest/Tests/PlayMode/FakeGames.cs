using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace Orangutan.Playtest.Tests
{
    /// <summary>Private games without any service: the network manager starts on this computer, everything after that is the real thing.</summary>
    internal sealed class FakeGames : IPrivateGames
    {
        public const string Code = "K7M2QX";

        private readonly int port;

        public FakeGames(int port)
        {
            this.port = port;
        }

        /// <summary>Thrown by the next try.</summary>
        public Exception Failure { get; set; }
        /// <summary>The next try takes until somebody cancels it.</summary>
        public bool TakesForever { get; set; }
        /// <summary>The next try succeeds although it was cancelled: the answer was on its way already.</summary>
        public bool AnswersAnyway { get; set; }
        public string JoinedWith { get; private set; }
        public int Hosted { get; private set; }
        public int Closed { get; private set; }

        public async Task<string> HostAsync(CancellationToken cancel)
        {
            Hosted++;
            await AnswerAsync(cancel);
            var manager = NetworkManager.Singleton;
            manager.GetComponent<OrangutanSandbox.Coop.CoopSession>().Prepare();
            ((UnityTransport)manager.NetworkConfig.NetworkTransport).SetConnectionData("127.0.0.1", (ushort)port, "127.0.0.1");
            manager.StartHost();
            return Code;
        }

        public async Task JoinAsync(string code, CancellationToken cancel)
        {
            JoinedWith = code;
            await AnswerAsync(cancel);
            throw new PrivateGameException(PrivateGameProblem.NoAnswer);        // one process holds only one side
        }

        public Task CloseAsync()
        {
            Closed++;
            return Task.CompletedTask;
        }

        private async Task AnswerAsync(CancellationToken cancel)
        {
            await Task.Yield();
            if (TakesForever)
            {
                if (AnswersAnyway)
                {
                    while (!cancel.IsCancellationRequested)
                    {
                        await Task.Yield();
                    }
                    return;
                }
                await Task.Delay(Timeout.Infinite, cancel);
            }
            if (Failure != null)
            {
                var now = Failure;
                Failure = null;
                throw now;
            }
        }
    }
}
