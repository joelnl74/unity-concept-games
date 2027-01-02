using System.Collections.Generic;
using System.IO;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A player at another computer as the host sees them. Walking and aiming are always the newest that arrived.
    /// Presses wait in line, so that none gets lost and none is skipped.
    /// </summary>
    internal sealed class RemotePlayer
    {
        private const int LongestLine = 32;

        private readonly Queue<MageCommand> presses = new Queue<MageCommand>(LongestLine);
        private MageCommand latest;
        private int latestNumber;

        public RemotePlayer(ulong id) => Id = id;

        public ulong Id { get; }

        /// <summary>The number of the last press that arrived. The other side stops repeating it.</summary>
        public int PressesSeen { get; private set; }

        /// <summary>The last step that the other side has.</summary>
        public int StepsSeen { get; set; }

        /// <summary>In the dungeon and playing. Until then the computer plays for them.</summary>
        public bool IsPlaying { get; set; }

        /// <summary>The next moment the host can, it sends the whole fight.</summary>
        public bool NeedsState { get; set; }

        public void Read(BinaryReader reader)
        {
            int number = reader.ReadInt32();
            int seen = reader.ReadInt32();
            MageCommand now = CommandCodec.Read(reader);
            if (number > latestNumber)
            {
                latestNumber = number;
                latest = now;
                StepsSeen = System.Math.Max(StepsSeen, seen);
            }
            int first = reader.ReadInt32();
            int count = reader.ReadByte();
            for (int i = 0; i < count; i++)
            {
                MageCommand press = CommandCodec.Read(reader);
                if (first + i == PressesSeen + 1 && presses.Count < LongestLine)
                {
                    PressesSeen++;
                    presses.Enqueue(press);
                }
            }
        }

        /// <summary>A cast waits until the mage can cast, just as it does for the player at this computer.</summary>
        public MageCommand Take(Mage mage)
        {
            var command = new MageCommand { Move = latest.Move, AimPoint = latest.AimPoint };
            if (presses.Count == 0)
            {
                return command;
            }
            MageCommand press = presses.Peek();
            bool isCast = press.CastForward || press.CastAround;
            if (isCast && !mage.IsDown && !mage.CanCast)
            {
                return command;
            }
            presses.Dequeue();
            // The aim of that moment, or a cast that waited would go to where the mouse is by now
            press.Move = latest.Move;
            return press;
        }
    }
}
