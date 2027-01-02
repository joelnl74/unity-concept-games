using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class StepsTests
    {
        private const ulong Host = 0;
        private const ulong Guest = 7;
        private const int Run = 99;

        [Test]
        public void Command_EveryField_ArrivesAtTheOtherSide()
        {
            object command = new MageCommand();
            foreach (FieldInfo field in typeof(MageCommand).GetFields())
            {
                Type type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
                object value = type == typeof(bool) ? true : type == typeof(Vector2) ? new Vector2(1f, -1f)
                    : type == typeof(float) ? 1f : (object)Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1);
                field.SetValue(command, value);
            }
            MageCommand arrived = SendOver((MageCommand)command);
            foreach (FieldInfo field in typeof(MageCommand).GetFields())
            {
                // The computer plays its own mages everywhere, so what they plan does not travel
                if (field.Name != nameof(MageCommand.Attuned))
                {
                    Assert.AreEqual(field.GetValue(command), field.GetValue(arrived), $"Add {field.Name} to CommandCodec");
                }
            }
        }

        [Test]
        public void State_PutIntoAnotherFight_GoesOnTheSame([Values(1, 2)] int seed, [Values] bool hasWarriors)
        {
            const int Steps = 7000;
            var time = System.Diagnostics.Stopwatch.StartNew();
            BattleRunner first = DungeonRun.Create(seed, hasWarriors);
            var commands = new MageCommand[Battle.PartySize];
            var visitor = DungeonRun.Pilot(0, seed);
            BattleRunner second = null;
            int copies = 0;
            for (int i = 1; i <= Steps && !first.Battle.IsOver; i++)
            {
                commands[0] = visitor.Think(first.Battle, DungeonRun.Step);
                first.Step(commands, 1);
                second?.Step(commands, 1);
                if (second != null && i % 50 == 0)
                {
                    Assert.AreEqual(first.Checksum(), second.Checksum(), $"Step {i}, {copies} copies, floor {first.Battle.RoomNumber}");
                }
                if (i % 700 == 350)
                {
                    // Sometimes into a new fight with another seed, sometimes over one that is under way
                    second = copies % 2 == 0 ? DungeonRun.Create(seed + 100, hasWarriors) : second;
                    byte[] state = first.Save();
                    second.Load(state);
                    copies++;
                    Assert.AreEqual(first.StepCount, second.StepCount);
                    UnityEngine.Debug.Log($"step {i} floor {first.Battle.RoomNumber} {first.Battle.Phase} {first.Battle.Crowd.SkeletonCount} alive: {state.Length} bytes, {time.ElapsedMilliseconds} ms");
                }
            }
            Assert.Greater(copies, 2);
        }

        [Test]
        public void State_WhileSomebodyStillChooses_GoesOnTheSame()
        {
            const int People = 3;
            BattleRunner first = DungeonRun.Create(4);
            BattleRunner second = DungeonRun.Create(5);
            var commands = new MageCommand[Battle.PartySize];
            first.Step(commands, People);
            first.Battle.Floor.Boons.Open(first.Battle.Mages, true);
            for (int i = 0; i < 100; i++)
            {
                commands[0].Rune = Element.Fire;
                first.Step(commands, People);
            }
            commands[0].Rune = null;
            Assert.IsTrue(first.Battle.Floor.Boons.IsWaiting(0, out float left));

            second.Load(first.Save());
            Assert.IsTrue(second.Battle.Floor.Boons.IsWaiting(0, out float leftThere));
            Assert.AreEqual(left, leftThere);
            int steps = 0;
            for (; first.Battle.Floor.Boons.IsOpen && steps < 2000; steps++)
            {
                first.Step(commands, People);
                second.Step(commands, People);
                Assert.AreEqual(first.Checksum(), second.Checksum(), $"{steps} steps later");
                Assert.AreEqual(first.Battle.Floor.Boons.IsOpen, second.Battle.Floor.Boons.IsOpen);
            }
            Assert.Less(steps, 2000, "The computer chooses in the end");
            for (int i = 0; i < Battle.PartySize; i++)
            {
                Assert.AreEqual(first.Battle.Mages[i].Boons.PartyPower, second.Battle.Mages[i].Boons.PartyPower);
                Assert.AreEqual(first.Battle.Mages[i].Health, second.Battle.Mages[i].Health);
            }
        }

        [Test]
        public void Checksum_OnePlayerTakesAnotherUpgrade_Differs([Values(0, 1, 2)] int slot)
        {
            BattleRunner first = ChooseWith(slot, Element.Fire);
            BattleRunner same = ChooseWith(slot, Element.Fire);
            BattleRunner other = ChooseWith(slot, Element.Water);
            Assert.AreEqual(first.Checksum(), same.Checksum());
            Assert.AreNotEqual(first.Checksum(), other.Checksum(), "Before the upgrade changes anything in the fight");
        }

        /// <summary>The same fight up to the choice of one player. The others still read.</summary>
        private static BattleRunner ChooseWith(int slot, Element key)
        {
            const int ThreePeople = 0b0111;
            BattleRunner runner = DungeonRun.Create(4);
            var commands = new MageCommand[Battle.PartySize];
            runner.Step(commands, ThreePeople);
            BoonOffer offer = runner.Battle.Floor.Boons[slot];
            runner.Battle.Floor.Boons.Open(runner.Battle.Mages, true);
            for (int i = 0; i < 200 && offer.IsOpen; i++)
            {
                commands[slot].Rune = offer.CanTake ? key : (Element?)null;
                runner.Step(commands, ThreePeople);
            }
            Assert.IsFalse(offer.IsOpen);
            return runner;
        }

        [Test]
        public void State_AtTheBoss_GoesOnTheSame()
        {
            BattleRunner first = DungeonRun.Create(4);
            BattleRunner second = DungeonRun.Create(5);
            var commands = new MageCommand[Battle.PartySize];
            AutoPilot visitor = DungeonRun.Pilot(0, 4);
            int i = 0;
            for (; i < 20000 && !first.Battle.TryGetBossHealth(out _); i++)
            {
                // Quickly down to the last hall
                first.Battle.Crowd.BeatAll();
                commands[0] = visitor.Think(first.Battle, DungeonRun.Step);
                first.Step(commands, 1);
            }
            Assert.IsTrue(first.Battle.TryGetBossHealth(out float before), $"No boss after {i} steps, floor {first.Battle.RoomNumber}");
            second.Load(first.Save());
            for (int step = 0; step < 1200 && !first.Battle.IsOver; step++)
            {
                commands[0] = visitor.Think(first.Battle, DungeonRun.Step);
                first.Step(commands, 1);
                second.Step(commands, 1);
                Assert.AreEqual(first.Checksum(), second.Checksum(), $"{step} steps into the fight");
            }
            first.Battle.TryGetBossHealth(out float after);
            UnityEngine.Debug.Log($"step boss after {i} steps, health {before} to {after}, {first.Battle.Phase}");
            Assert.Less(after, before);
        }

        [Test]
        public void State_WhenSomebodyComesBackToTheBoss_HasTheSameDoors([Values] bool areShut)
        {
            const int Both = 0b0011;
            BattleRunner first = DungeonRun.Create(4);
            BattleRunner second = DungeonRun.Create(5);
            var commands = new MageCommand[Battle.PartySize];
            AutoPilot host = DungeonRun.Pilot(0, 4);
            AutoPilot guest = DungeonRun.Pilot(1, 9);
            for (int i = 0; i < 20000 && (areShut ? !first.Battle.Doors.AreShut : first.Battle.Doors.Room == null); i++)
            {
                if (!first.Battle.TryGetBossHealth(out _) && first.Battle.Doors.Room == null)
                {
                    // Quickly down to the last hall
                    first.Battle.Crowd.BeatAll();
                }
                commands[0] = host.Think(first.Battle, DungeonRun.Step);
                first.Step(commands, 1);
            }
            Assert.AreEqual(areShut, first.Battle.Doors.AreShut);
            second.Load(first.Save());
            Assert.AreEqual(areShut, second.Battle.Doors.AreShut);
            for (int step = 0; step < 1500 && !first.Battle.IsOver; step++)
            {
                commands[0] = host.Think(first.Battle, DungeonRun.Step);
                commands[1] = guest.Think(first.Battle, DungeonRun.Step);
                first.Step(commands, Both);
                second.Step(commands, Both);
                Assert.AreEqual(first.Checksum(), second.Checksum(), $"{step} steps after coming back");
                if (first.Battle.Doors.AreShut)
                {
                    Assert.IsTrue(second.Battle.Doors.Room.IsInside(second.Battle.Mages[1].Position), $"Outside after {step} steps");
                }
            }
        }

        [Test]
        public void Checksum_WhenTheDoorsWaitOnOneSideOnly_Differs()
        {
            BattleRunner first = DungeonRun.Create(4);
            BattleRunner second = DungeonRun.Create(4);
            Assert.AreEqual(first.Checksum(), second.Checksum());
            second.Battle.Doors.Begin(DungeonRun.BossRoom());
            second.Battle.Doors.Tick(10f, 10f, 2f, DungeonRun.Step);
            Assert.AreNotEqual(first.Checksum(), second.Checksum());
        }

        [Test]
        public void Party_OnABadConnection_PlaysTheSameFight([Values(0, 2, 5)] int delay, [Values(0d, 0.1d)] double lost)
        {
            var connection = new BadConnection(3, delay, 2, lost);
            using var host = new HostSteps(connection.Connect(Host), Run, 0);
            using var guest = new GuestSteps(connection.Connect(Guest), Run, Host);
            host.Seat(1, Guest);
            BattleRunner hostFight = DungeonRun.Create(5);
            BattleRunner guestFight = DungeonRun.Create(6);
            var hostPlayer = DungeonRun.Pilot(0, 1);
            var guestPlayer = DungeonRun.Pilot(1, 2);
            const int Steps = 3000;
            var sums = new uint[Steps + 1];
            int wasPerson = 0;
            for (int i = 1; i <= Steps; i++)
            {
                connection.Tick();
                host.Offer(hostPlayer.Think(hostFight.Battle, DungeonRun.Step));
                Assert.IsTrue(host.TryStep(hostFight), "The host never waits");
                sums[hostFight.StepCount] = hostFight.Checksum();
                wasPerson += hostFight.Battle.Mages[1].IsHuman ? 1 : 0;
                guest.Offer(guestPlayer.Think(guestFight.Battle, DungeonRun.Step));
                while (guest.TryStep(guestFight))
                {
                    Assert.AreEqual(sums[guestFight.StepCount], guestFight.Checksum(), $"Step {guestFight.StepCount}");
                }
            }
            UnityEngine.Debug.Log($"behind {hostFight.StepCount - guestFight.StepCount} steps, in hand {guest.InHand}, waited {guest.TimesWaited}, " +
                $"{connection.Bytes / (Steps / 50)} bytes per second, largest {connection.LargestUnsure}");
            Assert.AreEqual(0, guest.TimesOutOfStep);
            Assert.Greater(wasPerson, Steps - 100);
            Assert.Less(hostFight.StepCount - guestFight.StepCount, 2 * delay + 14);
            Assert.LessOrEqual(connection.LargestUnsure, 1100);
        }

        [Test]
        public void Presses_OnABadConnection_AllArriveInOrder()
        {
            var connection = new BadConnection(4, 3, 3, 0.3d);
            using var host = new HostSteps(connection.Connect(Host), Run, 0);
            using var guest = new GuestSteps(connection.Connect(Guest), Run, Host);
            host.Seat(1, Guest);
            BattleRunner hostFight = DungeonRun.Create(5);
            BattleRunner guestFight = DungeonRun.Create(6);
            int typed = 0;
            int casts = 0;
            for (int i = 1; i <= 2000; i++)
            {
                connection.Tick();
                var command = new MageCommand();
                if (i > 200 && i < 1800 && i % 5 == 0)
                {
                    command.Rune = typed % 2 == 0 ? Element.Fire : (Element?)null;
                    command.CastForward = typed % 2 == 1;
                    typed++;
                }
                host.Offer(default);
                host.TryStep(hostFight);
                foreach (BattleEvent happened in hostFight.Battle.Events)
                {
                    casts += happened.Slot == 1 && happened.Kind == BattleEventKind.Cast && happened.Spell == SpellKind.FireSmall ? 1 : 0;
                }
                guest.Offer(command);
                while (guest.TryStep(guestFight))
                {
                }
            }
            Assert.AreEqual(typed / 2, casts);
        }

        [Test]
        public void Guest_AfterALongCut_ComesBack()
        {
            var connection = new BadConnection(5, 2, 1, 0d);
            using var host = new HostSteps(connection.Connect(Host), Run, 0);
            using var guest = new GuestSteps(connection.Connect(Guest), Run, Host);
            host.Seat(1, Guest);
            BattleRunner hostFight = DungeonRun.Create(5);
            BattleRunner guestFight = DungeonRun.Create(6);
            for (int i = 1; i <= 2500; i++)
            {
                connection.IsCut = i > 500 && i < 1500;
                connection.Tick();
                host.Offer(default);
                host.TryStep(hostFight);
                guest.Offer(default);
                while (guest.TryStep(guestFight))
                {
                }
            }
            Assert.Less(hostFight.StepCount - guestFight.StepCount, 15);
        }

        [Test]
        public void Seat_WhenThePlayerLeaves_GoesToTheComputer()
        {
            var connection = new BadConnection(5, 1, 0, 0d);
            using var host = new HostSteps(connection.Connect(Host), Run, 0);
            using var guest = new GuestSteps(connection.Connect(Guest), Run, Host);
            host.Seat(1, Guest);
            BattleRunner fight = DungeonRun.Create(5);
            for (int i = 0; i < 20; i++)
            {
                connection.Tick();
                guest.Offer(default);
                host.Offer(default);
                host.TryStep(fight);
            }
            Assert.IsTrue(fight.Battle.Mages[1].IsHuman);
            host.Leave(Guest);
            host.Offer(default);
            host.TryStep(fight);
            Assert.IsFalse(fight.Battle.Mages[1].IsHuman);
        }

        private static MageCommand SendOver(in MageCommand command)
        {
            var stream = new MemoryStream();
            CommandCodec.Write(new BinaryWriter(stream), command);
            stream.Position = 0;
            return CommandCodec.Read(new BinaryReader(stream));
        }
    }
}
