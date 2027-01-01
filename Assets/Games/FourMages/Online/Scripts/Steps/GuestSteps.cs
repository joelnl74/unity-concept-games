using System;
using System.Collections.Generic;
using System.IO;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A guest plays the steps of the host, in order and at an even pace. It keeps a few in hand, because they
    /// do not arrive evenly: more when the connection is bad, fewer when it is good.
    /// </summary>
    public sealed class GuestSteps : IBattleSteps, IDisposable
    {
        private const int StepsKept = 512;
        private const int FewestInHand = 1;
        private const int MostInHand = 10;
        /// <summary>After so many steps without waiting, one fewer in hand is tried. Five seconds.</summary>
        private const int CalmSteps = 250;
        /// <summary>A computer that stood still for a moment catches up this fast.</summary>
        private const int MostAtOnce = 6;
        private const int MostPressesSent = 16;
        /// <summary>How long to wait for the whole fight before asking again.</summary>
        private const int OffersBetweenAsks = 100;

        private readonly IPartyLink link;
        private readonly int run;
        private readonly ulong host;
        private readonly StepRecord[] waiting = new StepRecord[StepsKept];
        private readonly StepRecord skipped = new StepRecord();
        private readonly List<MageCommand> presses = new List<MageCommand>(MostPressesSent);
        private readonly MemoryStream buffer = new MemoryStream(1024);
        private readonly BinaryWriter writer;
        private byte[] state;
        private bool hasState;
        private int firstPress = 1;
        private int messages;
        private int newest;
        private int done;
        private int allowed;
        private int askedAgo = OffersBetweenAsks;
        private int calm;

        /// <param name="run">The same number as at the host.</param>
        public GuestSteps(IPartyLink link, int run, ulong host)
        {
            this.link = link;
            this.run = run;
            this.host = host;
            writer = new BinaryWriter(buffer);
            for (int i = 0; i < waiting.Length; i++)
            {
                waiting[i] = new StepRecord();
            }
            link.Received += OnReceived;
        }

        /// <summary>How many steps it tries to keep in hand. Each is two hundredths of a second of delay.</summary>
        public int InHand { get; private set; } = 2;

        /// <summary>How often the fight here turned out different from that of the host.</summary>
        public int TimesOutOfStep { get; private set; }

        /// <summary>How often a step was due and not there.</summary>
        public int TimesWaited { get; private set; }

        /// <summary>False until the first picture of the fight has arrived.</summary>
        public bool HasState => hasState;

        public void Dispose() => link.Received -= OnReceived;

        public void Offer(in MageCommand own)
        {
            askedAgo++;
            if (!hasState)
            {
                allowed = state != null ? 1 : 0;
                AskForState();
                return;
            }
            if (CommandCodec.HasPress(own))
            {
                presses.Add(own);
            }
            SendCommands(own);
            allowed = Pace(newest - done);
        }

        public bool TryStep(BattleRunner runner)
        {
            if (state != null)
            {
                runner.Load(state);
                state = null;
                hasState = true;
                done = runner.StepCount;
                newest = Math.Max(newest, done);
            }
            if (allowed <= 0 || newest <= done)
            {
                return false;
            }
            allowed--;
            StepRecord record = waiting[(done + 1) % StepsKept];
            runner.Step(record.Commands, record.People);
            done = runner.StepCount;
            if (record.Checksum.HasValue && record.Checksum.Value != runner.Checksum())
            {
                TimesOutOfStep++;
                AskForState();
            }
            return true;
        }

        private int Pace(int inHand)
        {
            if (inHand == 0)
            {
                TimesWaited++;
                calm = 0;
                InHand = Math.Min(MostInHand, InHand + 1);
                return 0;
            }
            calm++;
            if (calm > CalmSteps)
            {
                calm = 0;
                InHand = Math.Max(FewestInHand, InHand - 1);
            }
            int extra = inHand - InHand;
            // One more now and then is not seen. A large backlog goes faster.
            return extra <= 1 ? 1 : Math.Min(MostAtOnce, 1 + Math.Max(1, extra / 3));
        }

        private void AskForState()
        {
            if (askedAgo < OffersBetweenAsks)
            {
                return;
            }
            askedAgo = 0;
            link.Send(host, PartyMessage.NeedState, BitConverter.GetBytes(run), true);
        }

        private void SendCommands(in MageCommand own)
        {
            buffer.SetLength(0);
            writer.Write(run);
            writer.Write(++messages);
            writer.Write(newest);
            CommandCodec.Write(writer, own);
            writer.Write(firstPress);
            int count = Math.Min(presses.Count, MostPressesSent);
            writer.Write((byte)count);
            for (int i = 0; i < count; i++)
            {
                CommandCodec.Write(writer, presses[i]);
            }
            link.Send(host, PartyMessage.Commands, buffer.ToArray(), false);
        }

        private void OnReceived(ulong from, PartyMessage about, byte[] message)
        {
            bool isForRun = about == PartyMessage.State || about == PartyMessage.Steps;
            if (from != host || !isForRun || BitConverter.ToInt32(message, 0) != run)
            {
                return;
            }
            if (about == PartyMessage.State)
            {
                state = message.AsSpan(sizeof(int)).ToArray();
            }
            else
            {
                ReadSteps(new BinaryReader(new MemoryStream(message, sizeof(int), message.Length - sizeof(int))));
            }
        }

        private void ReadSteps(BinaryReader reader)
        {
            int seen = reader.ReadInt32();
            int gone = Math.Min(presses.Count, seen + 1 - firstPress);
            if (gone > 0)
            {
                presses.RemoveRange(0, gone);
                firstPress += gone;
            }
            int number = reader.ReadInt32();
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                // Known already, or after a gap: read over it
                bool isNext = number == newest + 1 && number - done < StepsKept;
                (isNext ? waiting[number % StepsKept] : skipped).Read(reader);
                newest += isNext ? 1 : 0;
                number++;
            }
        }
    }
}
