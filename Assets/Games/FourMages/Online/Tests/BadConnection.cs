using System;
using System.Collections.Generic;

namespace ConceptGames.FourMages.Online.Tests
{
    /// <summary>A party in one process. Messages take time, arrive unevenly, and some never do.</summary>
    internal sealed class BadConnection
    {
        private readonly Dictionary<ulong, End> ends = new Dictionary<ulong, End>();
        private readonly List<Letter> letters = new List<Letter>();
        private readonly Random random;
        private readonly int delay;
        private readonly int spread;
        private readonly double lost;
        private int now;

        /// <param name="delay">Steps for one way.</param>
        /// <param name="spread">At most so many steps more.</param>
        /// <param name="lost">The share that gets lost, 0 to 1.</param>
        public BadConnection(int seed, int delay, int spread, double lost)
        {
            random = new Random(seed);
            this.delay = delay;
            this.spread = spread;
            this.lost = lost;
        }

        public int Bytes { get; private set; }
        public int LargestUnsure { get; private set; }
        public bool IsCut { get; set; }

        public IPartyLink Connect(ulong id) => ends[id] = new End(this, id);

        public void Tick()
        {
            now++;
            for (int i = 0; i < letters.Count; i++)
            {
                if (letters[i].At <= now)
                {
                    Letter letter = letters[i];
                    letters.RemoveAt(i--);
                    ends[letter.To].Deliver(letter);
                }
            }
        }

        private void Post(ulong from, ulong to, PartyMessage about, byte[] message, bool isSure)
        {
            Bytes += message.Length;
            LargestUnsure = isSure ? LargestUnsure : Math.Max(LargestUnsure, message.Length);
            if (!isSure && (IsCut || random.NextDouble() < lost))
            {
                return;
            }
            letters.Add(new Letter { From = from, To = to, About = about, Message = message, At = now + delay + random.Next(spread + 1) });
        }

        private struct Letter
        {
            public ulong From;
            public ulong To;
            public PartyMessage About;
            public byte[] Message;
            public int At;
        }

        private sealed class End : IPartyLink
        {
            private readonly BadConnection connection;
            private readonly ulong id;

            public End(BadConnection connection, ulong id)
            {
                this.connection = connection;
                this.id = id;
            }

            public event Action<ulong, PartyMessage, byte[]> Received;

            public void Send(ulong to, PartyMessage about, byte[] message, bool isSure) => connection.Post(id, to, about, message, isSure);

            public void Deliver(in Letter letter) => Received?.Invoke(letter.From, letter.About, letter.Message);
        }
    }
}
