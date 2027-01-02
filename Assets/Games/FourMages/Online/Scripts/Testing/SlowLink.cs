using System;
using System.Collections.Generic;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Makes a good connection bad, for a test on one computer: late, uneven, and one in twenty gets lost.</summary>
    internal sealed class SlowLink : IPartyLink
    {
        private const double Lost = 0.05;
        private const double Unevenness = 0.5;

        private readonly IPartyLink link;
        private readonly double seconds;
        private readonly Random random = new Random();
        private readonly Queue<(double due, ulong from, PartyMessage about, byte[] message)> waiting =
            new Queue<(double, ulong, PartyMessage, byte[])>();
        private double now;

        public SlowLink(IPartyLink link, double seconds)
        {
            this.link = link;
            this.seconds = seconds;
            link.Received += OnReceived;
        }

        public event Action<ulong, PartyMessage, byte[]> Received;

        public void Send(ulong to, PartyMessage about, byte[] message, bool isSure)
        {
            if (isSure || random.NextDouble() >= Lost)
            {
                link.Send(to, about, message, isSure);
            }
        }

        /// <summary>Call every frame.</summary>
        public void Deliver(double time)
        {
            now = time;
            while (waiting.Count > 0 && waiting.Peek().due <= now)
            {
                (_, ulong from, PartyMessage about, byte[] message) = waiting.Dequeue();
                Received?.Invoke(from, about, message);
            }
        }

        private void OnReceived(ulong from, PartyMessage about, byte[] message)
        {
            waiting.Enqueue((now + seconds * (1.0 + random.NextDouble() * Unevenness), from, about, message));
        }
    }
}
