using System.IO;

namespace ConceptGames.FourMages.Online
{
    /// <summary>One step of the fight as the host played it: who was a person, and what each of them did.</summary>
    internal sealed class StepRecord
    {
        private const int ChecksumBit = 1 << 7;

        public int People { get; set; }
        public MageCommand[] Commands { get; } = new MageCommand[Battle.PartySize];

        /// <summary>After the step. Only once in a while, to see whether everybody is still the same.</summary>
        public uint? Checksum { get; set; }

        public void Write(BinaryWriter writer)
        {
            writer.Write((byte)(People | (Checksum.HasValue ? ChecksumBit : 0)));
            for (int i = 0; i < Commands.Length; i++)
            {
                if ((People & (1 << i)) != 0)
                {
                    CommandCodec.Write(writer, Commands[i]);
                }
            }
            if (Checksum.HasValue)
            {
                writer.Write(Checksum.Value);
            }
        }

        public void Read(BinaryReader reader)
        {
            int first = reader.ReadByte();
            People = first & ~ChecksumBit;
            for (int i = 0; i < Commands.Length; i++)
            {
                Commands[i] = (People & (1 << i)) != 0 ? CommandCodec.Read(reader) : default;
            }
            Checksum = (first & ChecksumBit) != 0 ? reader.ReadUInt32() : (uint?)null;
        }
    }
}
