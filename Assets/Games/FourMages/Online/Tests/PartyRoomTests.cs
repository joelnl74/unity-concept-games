using NUnit.Framework;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class PartyRoomTests
    {
        private const ulong Host = 0;
        private const ulong Robin = 7;
        private const ulong Sam = 8;
        private static readonly HeroClass[] Wanted = { HeroClass.Warrior, HeroClass.Mage, HeroClass.Mage, HeroClass.Mage };

        private BadConnection connection;
        private PartyRoom host;
        private PartyRoom guest;

        [SetUp]
        public void Open()
        {
            connection = new BadConnection(1, 1, 0, 0d);
            host = new PartyRoom(connection.Connect(Host), Host, Host, "Jo", HeroClass.Mage, default, Wanted);
            guest = new PartyRoom(connection.Connect(Robin), Robin, Host, "<b>Robin", HeroClass.Warrior);
            host.TryArrive(Robin, guest.OwnName, guest.OwnHero);
            Wait();
        }

        [TearDown]
        public void Close()
        {
            host.Dispose();
            guest.Dispose();
        }

        [Test]
        public void Arrive_Guest_SeesTheSameSeatsAsTheHost()
        {
            Assert.AreEqual(1, guest.OwnSlot);
            for (int i = 0; i < Battle.PartySize; i++)
            {
                Assert.AreEqual(host.SeatAt(i), guest.SeatAt(i));
            }
            Assert.AreEqual("bRobin", guest.SeatAt(1).Name);
            Assert.AreEqual(HeroClass.Warrior, host.SeatAt(1).Hero);
            Assert.IsNull(guest.SeatAt(2).Player);
        }

        [Test]
        public void Choose_Guest_ChangesItForEverybody()
        {
            guest.Choose("Rob", HeroClass.Mage);
            Wait();
            Wait();
            Assert.AreEqual("Rob", host.SeatAt(1).Name);
            Assert.AreEqual(HeroClass.Mage, guest.SeatAt(1).Hero);
        }

        [Test]
        public void BeginRun_Host_TakesTheGuestAlongWithTheSameSeed()
        {
            PartyRun atHost = null;
            PartyRun atGuest = null;
            host.RunBegan += run => atHost = run;
            guest.RunBegan += run => atGuest = run;
            host.BeginRun(42);
            Wait();
            Assert.AreEqual(atHost.Seed, atGuest.Seed);
            Assert.AreEqual(1, atGuest.OwnSlot);
            CollectionAssert.AreEqual(new[] { "Jo", "bRobin", null, null }, atGuest.Names);
        }

        [Test]
        public void BeginRun_DifferentLevels_AreTheSameOnBothSides()
        {
            PartyRun atHost = null;
            PartyRun atGuest = null;
            host.RunBegan += run => atHost = run;
            guest.RunBegan += run => atGuest = run;
            host.Choose("Jo", HeroClass.Mage, new HeroProgress(2, 1 << (int)Talent.LongMarks, true));
            guest.Choose("Robin", HeroClass.Warrior, new HeroProgress(99, ~0));
            Wait();
            host.BeginRun(42);
            Wait();
            CollectionAssert.AreEqual(atHost.Progress, atGuest.Progress);
            Assert.AreEqual(HeroProgress.MostLevels, atHost.Progress[1].Level, "Never more than there is");
            Assert.IsTrue(atGuest.Progress[0].Has(Talent.LongMarks));
            Assert.IsTrue(atGuest.Progress[0].IsNew);
            Assert.IsFalse(atGuest.Progress[3].IsNew, "The computer knows all elements");
            Assert.AreEqual(2, atGuest.Progress[3].Level, "The computer gets the lowest level of the players");
        }

        [Test]
        public void Arrive_DuringARun_PlaysWithWhatTheRunBeganWith()
        {
            PartyRun atHost = null;
            host.RunBegan += run => atHost = run;
            host.BeginRun(42);
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Mage, new HeroProgress(4, 0));
            PartyRun atLate = null;
            late.RunBegan += run => atLate = run;
            host.TryArrive(Sam, "Sam", HeroClass.Mage, late.OwnProgress);
            Wait();
            CollectionAssert.AreEqual(atHost.Progress, atLate.Progress);
        }

        [Test]
        public void Arrive_DuringARun_GoesStraightIntoTheDungeon()
        {
            host.BeginRun(42);
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Mage);
            PartyRun atLate = null;
            late.RunBegan += run => atLate = run;
            Assert.IsTrue(host.TryArrive(Sam, "Sam", HeroClass.Mage));
            Wait();
            Assert.AreEqual(2, atLate.OwnSlot);
            Assert.AreEqual(42, atLate.Seed);
        }

        [Test]
        public void BeginRun_TheMomentSomebodyArrives_StartsOnce()
        {
            int runs = 0;
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Mage);
            late.RunBegan += _ => runs++;
            host.Changed += () =>
            {
                if (!host.IsRunning)
                {
                    host.BeginRun(3);
                }
            };
            host.TryArrive(Sam, "Sam", HeroClass.Mage);
            Wait();
            Assert.AreEqual(1, runs);
        }

        [Test]
        public void Arrive_WhenEveryPlaceIsTaken_IsRefused()
        {
            connection.Connect(Sam);
            connection.Connect(Sam + 1);
            connection.Connect(Sam + 2);
            Assert.IsTrue(host.TryArrive(Sam, "a", HeroClass.Mage));
            Assert.IsTrue(host.TryArrive(Sam + 1, "b", HeroClass.Mage));
            Assert.IsFalse(host.TryArrive(Sam + 2, "c", HeroClass.Mage));
        }

        [Test]
        public void EndRun_Host_BringsEverybodyBack()
        {
            bool isBack = false;
            guest.RunEnded += () => isBack = true;
            host.BeginRun(42);
            Wait();
            host.EndRun();
            Wait();
            Assert.IsTrue(isBack);
            Assert.IsFalse(guest.IsRunning);
        }

        [Test]
        public void EndRun_HostWhileTheGuestReadsTheResult_LetsTheGuestFinish()
        {
            PartyRun atGuest = null;
            int timesBack = 0;
            guest.RunBegan += run => atGuest = run;
            guest.RunEnded += () => timesBack++;
            host.BeginRun(1);
            Wait();
            atGuest.IsOver = true;
            host.EndRun();
            Wait();
            Assert.AreEqual(0, timesBack);
            Assert.IsFalse(guest.IsRunning);
            guest.EndRun();
            Assert.AreEqual(1, timesBack);
            host.BeginRun(2);
            Wait();
            Assert.AreEqual(2, atGuest.Seed);
        }

        [Test]
        public void EndRun_Guest_WaitsInTheLobbyUntilTheNextRun()
        {
            int runs = 0;
            guest.RunBegan += _ => runs++;
            host.BeginRun(1);
            Wait();
            guest.EndRun();
            Assert.IsTrue(guest.IsRunning);
            host.EndRun();
            host.BeginRun(2);
            Wait();
            Assert.AreEqual(2, runs);
        }

        [Test]
        public void Choose_AnyPlayer_ChangesWhatTheComputerPlaysForEverybody()
        {
            Assert.AreEqual(HeroClass.Mage, guest.SeatAt(2).Hero, "The guest is the warrior");
            guest.Choose(guest.OwnName, HeroClass.Mage);
            Wait();
            Wait();
            Assert.AreEqual(HeroClass.Warrior, host.SeatAt(2).Hero);
            Assert.AreEqual(HeroClass.Warrior, guest.SeatAt(2).Hero);
            Assert.AreEqual(HeroClass.Mage, guest.SeatAt(3).Hero);
        }

        [Test]
        public void BeginRun_TwoMages_TakeTheSameWarriorAlong()
        {
            PartyRun atHost = null;
            PartyRun atGuest = null;
            host.RunBegan += run => atHost = run;
            guest.RunBegan += run => atGuest = run;
            guest.Choose(guest.OwnName, HeroClass.Mage);
            Wait();
            host.BeginRun(42);
            Wait();
            CollectionAssert.AreEqual(new[] { HeroClass.Mage, HeroClass.Mage, HeroClass.Warrior, HeroClass.Mage }, atHost.Heroes);
            CollectionAssert.AreEqual(atHost.Heroes, atGuest.Heroes);
        }

        [Test]
        public void Arrive_DuringARun_TakesOverAHeroOfTheChosenClass()
        {
            guest.Choose(guest.OwnName, HeroClass.Mage);
            Wait();
            host.BeginRun(42);
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Mage);
            PartyRun atLate = null;
            late.RunBegan += run => atLate = run;
            host.TryArrive(Sam, "Sam", HeroClass.Mage);
            Wait();
            Assert.AreEqual(3, atLate.OwnSlot, "The computer's warrior is in the third place");
            Assert.AreEqual(HeroClass.Mage, atLate.Heroes[3]);
        }

        [Test]
        public void Arrive_DuringARunWithoutThatClass_TakesOverAnotherHeroAndChangesNothing()
        {
            PartyRun atHost = null;
            host.RunBegan += run => atHost = run;
            host.BeginRun(42);
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Warrior);
            PartyRun atLate = null;
            late.RunBegan += run => atLate = run;
            Assert.IsTrue(host.TryArrive(Sam, "Sam", HeroClass.Warrior));
            Wait();
            Assert.AreEqual(2, atLate.OwnSlot);
            Assert.AreEqual(HeroClass.Mage, atLate.Heroes[2]);
            CollectionAssert.AreEqual(atHost.Heroes, atLate.Heroes);
            Assert.AreEqual(HeroClass.Warrior, host.SeatAt(2).Hero, "In the next run they play what they chose");
        }

        [Test]
        public void Leave_DuringARun_KeepsTheHeroForWhoeverComesNext()
        {
            PartyRun atLate = null;
            host.BeginRun(42);
            Wait();
            host.Leave(Robin);
            using var late = new PartyRoom(connection.Connect(Sam), Sam, Host, "Sam", HeroClass.Warrior);
            late.RunBegan += run => atLate = run;
            host.TryArrive(Sam, "Sam", HeroClass.Warrior);
            Wait();
            Assert.AreEqual(1, atLate.OwnSlot);
            Assert.AreEqual(HeroClass.Warrior, atLate.Heroes[1]);
        }

        [Test]
        public void Leave_DuringARun_TellsTheOthers()
        {
            host.BeginRun(1);
            Wait();
            host.Leave(Robin);
            Assert.IsNull(host.SeatAt(1).Player);
        }

        private void Wait()
        {
            connection.Tick();
            connection.Tick();
        }
    }
}
