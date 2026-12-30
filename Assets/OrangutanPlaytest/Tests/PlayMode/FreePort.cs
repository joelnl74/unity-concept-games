using System.Net;
using System.Net.Sockets;
using System.Reflection;
using NUnit.Framework;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// A UDP port that nobody uses, for the room. Several copies of the project are tested on one computer at the same time, and only
    /// one of them could have the port of the game.
    /// </summary>
    public static class FreePort
    {
        /// <summary>The room hosts and joins there from now on.</summary>
        public static int GiveTo(PlaytestPanel panel)
        {
            int port;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
            }
            var field = typeof(PlaytestPanel).GetField("localPort", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "PlaytestPanel keeps its port somewhere else now");
            field.SetValue(panel, port);
            return port;
        }
    }
}
