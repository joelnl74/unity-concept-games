using System.Threading;
using System.Threading.Tasks;

namespace Orangutan.Playtest
{
    /// <summary>
    /// A private game for two over the internet. Nothing is contacted before the first call. Both ways in start the network manager
    /// of the room; from there on everything goes as it does between two windows on one computer. What goes wrong comes out as an
    /// exception that <see cref="PrivateGameFault"/> can name.
    /// </summary>
    public interface IPrivateGames
    {
        /// <summary>Opens a game and gives the code a friend needs.</summary>
        Task<string> HostAsync(CancellationToken cancel);

        /// <summary>Done once the host let this window in, or began to send the town.</summary>
        Task JoinAsync(string code, CancellationToken cancel);

        /// <summary>Ends the game for the host, leaves it for the guest. Safe to call when there is none.</summary>
        Task CloseAsync();
    }
}
