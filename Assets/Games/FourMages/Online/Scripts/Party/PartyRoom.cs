using System;
using System.IO;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Who is in the party, and whether it is in the dungeon. The host decides; a guest asks, and shows what the
    /// host says. Knows nothing about scenes or about how the messages travel.
    /// </summary>
    public sealed class PartyRoom : IDisposable
    {
        public const int LongestName = 16;
        private const int NoSeat = -1;
        private const byte Computer = 0;
        private const byte Person = 1;

        private readonly IPartyLink link;
        private readonly ulong ownId;
        private readonly ulong hostId;
        private readonly PartySeat[] seats = new PartySeat[Battle.PartySize];
        private readonly HeroClass[] wanted;
        private readonly HeroClass[] heroes = new HeroClass[Battle.PartySize];
        private HeroProgress[] progress = new HeroProgress[Battle.PartySize];
        private PartyRun run;
        private HostSteps hostSteps;
        private GuestSteps guestSteps;
        private int seed;

        /// <param name="wanted">Host only: what a good party has, for the class of the empty places. Null: mages.</param>
        public PartyRoom(IPartyLink link, ulong ownId, ulong hostId, string name, HeroClass hero,
            HeroProgress ownProgress = default, HeroClass[] wanted = null)
        {
            this.wanted = wanted ?? Array.Empty<HeroClass>();
            this.link = link;
            this.ownId = ownId;
            this.hostId = hostId;
            OwnName = Tidy(name);
            OwnHero = hero;
            OwnProgress = ownProgress.Clamped(hero);
            if (IsHost)
            {
                seats[0] = new PartySeat { Player = ownId, Name = OwnName, Hero = hero, Progress = OwnProgress };
                FillEmptySeats();
            }
            link.Received += OnReceived;
        }

        /// <summary>Somebody came, left or chose something.</summary>
        public event Action Changed;

        /// <summary>Go into the dungeon with this.</summary>
        public event Action<PartyRun> RunBegan;

        /// <summary>Out of the dungeon, back to the lobby.</summary>
        public event Action RunEnded;

        public bool IsHost => ownId == hostId;
        public string OwnName { get; private set; }
        public HeroClass OwnHero { get; private set; }
        public HeroProgress OwnProgress { get; private set; }

        /// <summary>-1 until the host has given this player a place.</summary>
        public int OwnSlot => Array.FindIndex(seats, seat => seat.Player == ownId);

        /// <summary>The party is in the dungeon, with or without this player.</summary>
        public bool IsRunning { get; private set; }

        public PartySeat SeatAt(int slot) => seats[slot];

        /// <summary>How the connection did in this run, for the log.</summary>
        public string Report => guestSteps == null ? "host"
            : $"out of step {guestSteps.TimesOutOfStep}, waited {guestSteps.TimesWaited}, in hand {guestSteps.InHand}";

        public void Dispose()
        {
            link.Received -= OnReceived;
            LeaveRun();
        }

        /// <summary>
        /// Host only. False: every place is taken by a person. Who comes in during a run takes over a hero that is
        /// already there: one of the class they chose, or any other when there is none.
        /// </summary>
        public bool TryArrive(ulong player, string name, HeroClass hero, HeroProgress theirs = default)
        {
            int slot = FindSeatFor(hero);
            if (slot < 0)
            {
                return false;
            }
            seats[slot] = new PartySeat { Player = player, Name = Tidy(name), Hero = hero, Progress = theirs.Clamped(hero) };
            // Who listens to Changed may begin a run at once, and that run takes the newcomer along by itself
            bool comesInLater = IsRunning;
            if (comesInLater)
            {
                hostSteps.Seat(slot, player);
                run.Rename(slot, seats[slot].Name);
            }
            TellEverybody();
            if (comesInLater)
            {
                link.Send(player, PartyMessage.Start, StartMessage(), true);
            }
            return true;
        }

        /// <summary>Host only. The computer takes the place.</summary>
        public void Leave(ulong player)
        {
            int slot = Array.FindIndex(seats, seat => seat.Player == player);
            if (slot < 0)
            {
                return;
            }
            seats[slot] = default;
            if (IsRunning)
            {
                hostSteps.Leave(player);
                run.Rename(slot, null);
            }
            TellEverybody();
        }

        public void Choose(string name, HeroClass hero, HeroProgress ownProgress = default)
        {
            OwnName = Tidy(name);
            OwnHero = hero;
            OwnProgress = ownProgress.Clamped(hero);
            if (IsHost)
            {
                seats[0].Name = OwnName;
                seats[0].Hero = hero;
                seats[0].Progress = OwnProgress;
                TellEverybody();
                return;
            }
            link.Send(hostId, PartyMessage.Seat, MessageOf(WriteChoice), true);
        }

        /// <summary>Host only. Everybody goes into the dungeon.</summary>
        public void BeginRun(int newSeed)
        {
            LeaveRun();
            seed = newSeed;
            IsRunning = true;
            hostSteps = new HostSteps(link, seed, 0);
            for (int i = 0; i < seats.Length; i++)
            {
                heroes[i] = seats[i].Hero;
                if (i > 0 && seats[i].Player is ulong player)
                {
                    hostSteps.Seat(i, player);
                }
            }
            progress = HeroProgress.FillParty(
                Array.ConvertAll(seats, seat => seat.Progress), Array.ConvertAll(seats, seat => seat.Player.HasValue), heroes);
            run = new PartyRun(seed, 0, Names(), (HeroClass[])heroes.Clone(), hostSteps, (HeroProgress[])progress.Clone());
            ToGuests(PartyMessage.Start, StartMessage());
            RunBegan?.Invoke(run);
        }

        /// <summary>The host takes everybody along to the lobby. A guest goes alone and waits there.</summary>
        public void EndRun()
        {
            if (run == null)
            {
                return;
            }
            LeaveRun();
            if (IsHost)
            {
                IsRunning = false;
                ToGuests(PartyMessage.BackToLobby, Array.Empty<byte>());
            }
            RunEnded?.Invoke();
        }

        private int FindSeatFor(HeroClass hero)
        {
            int first = -1;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i].Player.HasValue)
                {
                    continue;
                }
                if (!IsRunning || heroes[i] == hero)
                {
                    return i;
                }
                first = first < 0 ? i : first;
            }
            return first;
        }

        /// <summary>Host only. What the computer plays in the next run depends on what the players chose.</summary>
        private void FillEmptySeats()
        {
            HeroClass[] party = Array.ConvertAll(seats, seat => seat.Hero);
            FriendClasses.Fill(party, Array.ConvertAll(seats, seat => seat.Player.HasValue), wanted);
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].Hero = party[i];
            }
        }

        private void LeaveRun()
        {
            hostSteps?.Dispose();
            guestSteps?.Dispose();
            hostSteps = null;
            guestSteps = null;
            run = null;
        }

        private void OnReceived(ulong from, PartyMessage about, byte[] message)
        {
            if (IsHost)
            {
                if (about == PartyMessage.Seat)
                {
                    ReadChoice(from, new BinaryReader(new MemoryStream(message)));
                }
                return;
            }
            if (from != hostId)
            {
                return;
            }
            switch (about)
            {
                case PartyMessage.Lobby:
                    ReadSeats(new BinaryReader(new MemoryStream(message)));
                    break;
                case PartyMessage.Start:
                    FollowRun(new BinaryReader(new MemoryStream(message)));
                    break;
                case PartyMessage.BackToLobby:
                    IsRunning = false;
                    // Whoever still reads the result or chooses a talent goes back by themselves
                    if (run is { IsOver: false })
                    {
                        EndRun();
                    }
                    Changed?.Invoke();
                    break;
            }
        }

        private void FollowRun(BinaryReader reader)
        {
            LeaveRun();
            seed = reader.ReadInt32();
            for (int i = 0; i < heroes.Length; i++)
            {
                heroes[i] = HeroOf(reader.ReadByte());
                progress[i] = ReadProgress(reader, heroes[i]);
            }
            IsRunning = true;
            guestSteps = new GuestSteps(link, seed, hostId);
            run = new PartyRun(seed, OwnSlot, Names(), (HeroClass[])heroes.Clone(), guestSteps, (HeroProgress[])progress.Clone());
            RunBegan?.Invoke(run);
        }

        private byte[] StartMessage()
        {
            return MessageOf(writer =>
            {
                writer.Write(seed);
                for (int i = 0; i < heroes.Length; i++)
                {
                    writer.Write((byte)heroes[i]);
                    WriteProgress(writer, progress[i]);
                }
            });
        }

        private void ReadChoice(ulong from, BinaryReader reader)
        {
            int slot = Array.FindIndex(seats, seat => seat.Player == from);
            if (slot < 0)
            {
                return;
            }
            seats[slot].Hero = HeroOf(reader.ReadByte());
            seats[slot].Progress = ReadProgress(reader, seats[slot].Hero);
            seats[slot].Name = Tidy(reader.ReadString());
            TellEverybody();
        }

        private void WriteChoice(BinaryWriter writer)
        {
            writer.Write((byte)OwnHero);
            WriteProgress(writer, OwnProgress);
            writer.Write(OwnName);
        }

        private void TellEverybody()
        {
            FillEmptySeats();
            ToGuests(PartyMessage.Lobby, MessageOf(WriteSeats));
            Changed?.Invoke();
        }

        private void WriteSeats(BinaryWriter writer)
        {
            writer.Write(IsRunning);
            foreach (PartySeat seat in seats)
            {
                writer.Write(seat.Player.HasValue ? Person : Computer);
                writer.Write((byte)seat.Hero);
                if (seat.Player is ulong player)
                {
                    writer.Write(player);
                    writer.Write(seat.Name);
                    WriteProgress(writer, seat.Progress);
                }
            }
        }

        private void ReadSeats(BinaryReader reader)
        {
            IsRunning = reader.ReadBoolean();
            for (int i = 0; i < seats.Length; i++)
            {
                bool isPerson = reader.ReadByte() == Person;
                HeroClass hero = HeroOf(reader.ReadByte());
                seats[i] = isPerson ? ReadPerson(reader, hero) : new PartySeat { Hero = hero };
                if (run != null && run.Names[i] != seats[i].Name)
                {
                    run.Rename(i, seats[i].Name);
                }
            }
            Changed?.Invoke();
        }

        private static PartySeat ReadPerson(BinaryReader reader, HeroClass hero)
        {
            var seat = new PartySeat { Player = reader.ReadUInt64(), Name = Tidy(reader.ReadString()), Hero = hero };
            seat.Progress = ReadProgress(reader, hero);
            return seat;
        }

        private static void WriteProgress(BinaryWriter writer, HeroProgress progress)
        {
            writer.Write((byte)progress.Level);
            writer.Write(progress.Talents);
            writer.Write(progress.IsNew);
        }

        /// <summary>From another computer, so never more than the game allows.</summary>
        private static HeroProgress ReadProgress(BinaryReader reader, HeroClass hero)
        {
            return new HeroProgress(reader.ReadByte(), reader.ReadInt32(), reader.ReadBoolean()).Clamped(hero);
        }

        private void ToGuests(PartyMessage about, byte[] message)
        {
            foreach (PartySeat seat in seats)
            {
                if (seat.Player is ulong player && player != ownId)
                {
                    link.Send(player, about, message, true);
                }
            }
        }

        private string[] Names() => Array.ConvertAll(seats, seat => seat.Name);

        /// <summary>From another computer, so never a class that the game does not have.</summary>
        internal static HeroClass HeroOf(byte number) => Enum.IsDefined(typeof(HeroClass), (int)number) ? (HeroClass)number : HeroClass.Mage;

        /// <summary>A name from another computer is shown on this one, so it may not be long or hold tags.</summary>
        public static string Tidy(string name)
        {
            string tidy = (name ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty).Replace("\n", " ").Trim();
            return tidy.Length > LongestName ? tidy.Substring(0, LongestName) : tidy;
        }

        private static byte[] MessageOf(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            write(writer);
            return stream.ToArray();
        }
    }
}
