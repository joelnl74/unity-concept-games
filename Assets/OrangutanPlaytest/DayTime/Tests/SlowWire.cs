using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Orangutan.Playtest.Tests
{
    // Stands between a guest and the host on this PC and passes every packet on later, in both directions. The transport's own
    // delay simulator no longer does anything in the installed version.
    internal sealed class SlowWire : IDisposable
    {
        private readonly Socket guestSide = Open();
        private readonly Socket hostSide = Open();
        private readonly Queue<(long due, byte[] data)> toHost = new Queue<(long, byte[])>();
        private readonly Queue<(long due, byte[] data)> toGuest = new Queue<(long, byte[])>();
        private readonly EndPoint host;
        private readonly long delay;
        private readonly Thread thread;
        private EndPoint guest;
        private volatile bool isClosing;
        private long passed;

        public SlowWire(int hostPort, float seconds)
        {
            host = new IPEndPoint(IPAddress.Loopback, hostPort);
            delay = (long)(seconds * Stopwatch.Frequency);
            Port = ((IPEndPoint)guestSide.LocalEndPoint).Port;
            thread = new Thread(Run) { IsBackground = true, Name = "SlowWire" };
            thread.Start();
        }

        public int Port { get; }
        public long BytesToGuest => Interlocked.Read(ref passed);

        public void Dispose()
        {
            isClosing = true;
            thread.Join();
            guestSide.Dispose();
            hostSide.Dispose();
        }

        private static Socket Open()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            // a closed port on the other side must not end the wire
            socket.IOControl(unchecked((int)0x9800000C), new byte[4], null);
            return socket;
        }

        private void Run()
        {
            var buffer = new byte[65536];
            while (!isClosing)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                while (guestSide.Available > 0)
                {
                    int n = guestSide.ReceiveFrom(buffer, ref from);
                    guest = from;
                    toHost.Enqueue((Stopwatch.GetTimestamp() + delay, buffer.AsSpan(0, n).ToArray()));
                }
                while (hostSide.Available > 0)
                {
                    int n = hostSide.ReceiveFrom(buffer, ref from);
                    toGuest.Enqueue((Stopwatch.GetTimestamp() + delay, buffer.AsSpan(0, n).ToArray()));
                    Interlocked.Add(ref passed, n);
                }
                while (toHost.Count > 0 && toHost.Peek().due <= Stopwatch.GetTimestamp())
                {
                    hostSide.SendTo(toHost.Dequeue().data, host);
                }
                while (guest != null && toGuest.Count > 0 && toGuest.Peek().due <= Stopwatch.GetTimestamp())
                {
                    guestSide.SendTo(toGuest.Dequeue().data, guest);
                }
                Thread.Sleep(1);
            }
        }
    }
}
