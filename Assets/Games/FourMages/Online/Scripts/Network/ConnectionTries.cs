using System;
using System.Threading.Tasks;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Connects, and tries again by itself when that can help. A guest who comes back just after losing the
    /// connection is sometimes too early for the service or for the host.
    /// </summary>
    public sealed class ConnectionTries
    {
        private readonly int most;
        private readonly Func<Exception, OnlineFault> faultOf;

        public ConnectionTries(int most, Func<Exception, OnlineFault> faultOf)
        {
            this.most = most;
            this.faultOf = faultOf;
        }

        /// <param name="beforeAgain">Cleans up and waits. Gets the number of the try that follows, from 2.</param>
        public async Task RunAsync(Func<Task> connect, Func<int, Task> beforeAgain)
        {
            for (int number = 1; ; number++)
            {
                try
                {
                    await connect();
                    return;
                }
                catch (Exception error) when (number < most && CanHelp(error))
                {
                    Debug.Log($"Try {number} of {most} failed, trying again: {OnlineFaults.NameOf(error)}");
                }
                await beforeAgain(number + 1);
            }
        }

        /// <summary>A full party, a wrong code or another version stays that way.</summary>
        private bool CanHelp(Exception error)
        {
            return error is not OperationCanceledException
                && faultOf(error) is OnlineFault.NoAnswer or OnlineFault.TooManyTries or OnlineFault.Unknown;
        }
    }
}
