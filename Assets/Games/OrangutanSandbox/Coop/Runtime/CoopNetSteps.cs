using System;
using System.Collections;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// A step for the two-window test about the connection itself.
    ///   net=seconds                  how long a message is on its way there and back, and what arrives here in a second
    /// The sizes are what Netcode hands over in one piece. Around each piece come about 100 bytes more on the wire, for the
    /// transport, the encryption, the relay and UDP. What one window receives, the other one sent.
    /// </summary>
    public static class CoopNetSteps
    {
        private const float RttInterval = 0.25f;        // s

        public static bool Knows(string verb) => verb == "net";

        public static IEnumerator Run(string value)
        {
            var manager = NetworkManager.Singleton;
            var transport = manager.NetworkConfig.NetworkTransport;
            float seconds = float.Parse(value, CultureInfo.InvariantCulture);
            long bytes = 0;
            int pieces = 0, samples = 0;
            ulong sum = 0, least = ulong.MaxValue, most = 0;
            void Count(NetworkEvent kind, ulong sender, ArraySegment<byte> data, float time)
            {
                if (kind == NetworkEvent.Data)
                {
                    bytes += data.Count;
                    pieces++;
                }
            }
            transport.OnTransportEvent += Count;
            float begun = Time.realtimeSinceStartup;
            for (float next = 0f; Time.realtimeSinceStartup - begun < seconds && manager != null && manager.IsListening;)
            {
                if (Time.realtimeSinceStartup - begun >= next)
                {
                    next += RttInterval;
                    ulong other = NetworkManager.ServerClientId;
                    foreach (ulong client in manager.ConnectedClientsIds)
                    {
                        other = client != manager.LocalClientId ? client : other;
                    }
                    ulong rtt = transport.GetCurrentRtt(manager.IsServer ? other : NetworkManager.ServerClientId);
                    sum += rtt;
                    least = Math.Min(least, rtt);
                    most = Math.Max(most, rtt);
                    samples++;
                }
                yield return null;
            }
            transport.OnTransportEvent -= Count;
            float took = Time.realtimeSinceStartup - begun;
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[os-test] net over {0:0.0} s: there and back {1} ms on average, {2} to {3}; arrives {4:0} bytes/s in {5:0} pieces/s",
                took, samples > 0 ? sum / (ulong)samples : 0, least, most, bytes / took, pieces / took));
        }
    }
}
