using System;
using System.IO;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>What a guest shows at the door: which build of the game, a name, and a class with its level and talents.</summary>
    internal readonly struct PartyTicket
    {
        private readonly string build;

        public PartyTicket(string name, HeroClass hero, HeroProgress progress) : this(ThisBuild, name, hero, progress)
        {
        }

        private PartyTicket(string build, string name, HeroClass hero, HeroProgress progress)
        {
            this.build = build;
            Name = name;
            Hero = hero;
            Progress = progress;
        }

        public string Name { get; }
        public HeroClass Hero { get; }

        /// <summary>As the guest says it: the room clamps it.</summary>
        public HeroProgress Progress { get; }

        /// <summary>Every computer works out the fight by itself, so they need exactly the same game.</summary>
        public bool IsSameGame => build == ThisBuild;

        private static string ThisBuild => Application.version + " " + Application.buildGUID;

        public byte[] ToBytes()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(build);
            writer.Write(Name);
            writer.Write((byte)Hero);
            writer.Write(Progress.Level);
            writer.Write(Progress.Talents);
            return stream.ToArray();
        }

        public static bool TryRead(byte[] bytes, out PartyTicket ticket)
        {
            ticket = default;
            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes ?? Array.Empty<byte>()));
                ticket = new PartyTicket(reader.ReadString(), reader.ReadString(), PartyRoom.HeroOf(reader.ReadByte()),
                    new HeroProgress(reader.ReadInt32(), reader.ReadInt32()));
                return true;
            }
            catch (Exception error) when (error is IOException || error is FormatException)
            {
                return false;
            }
        }
    }
}
