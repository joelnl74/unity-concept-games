using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    public sealed class CoopRulesTests
    {
        private const byte Host = SeatClaims.Host, Guest = SeatClaims.Guest, Nobody = SeatClaims.Nobody;

        [Test]
        public void TheFirstGetsTheWheelAndTheSecondTheOtherSeat()
        {
            var seats = new SeatClaims();
            Assert.AreEqual(CartSeat.Driver, seats.Sit(Guest, true));
            Assert.AreEqual(CartSeat.Passenger, seats.Sit(Host, true));
            Assert.AreEqual(CartSeat.Driver, seats.Sit(Guest, true), "asking again changes nothing");
            Assert.AreEqual(Guest, seats.Now.Owner);
            Assert.AreEqual(1, seats.Now.Turn);
        }

        [Test]
        public void SwappingSeatsHandsTheCartOver()
        {
            var seats = new SeatClaims();
            seats.Sit(Host, true);
            seats.Sit(Guest, true);
            Assert.AreEqual(0, seats.Now.Turn, "the host moved it already");
            seats.Leave(Host);
            Assert.AreEqual(Host, seats.Now.Owner, "it rolls on where it was driven");
            seats.Leave(Guest);
            Assert.AreEqual(CartSeat.Driver, seats.Sit(Guest, true));
            Assert.AreEqual(CartSeat.Passenger, seats.Sit(Host, true));
            Assert.AreEqual(Guest, seats.Now.Owner);
            Assert.AreEqual(1, seats.Now.Turn);
            Assert.AreEqual(Nobody, new SeatClaims().Now.Driver);
        }

        [Test]
        public void OfTwoAtTheSameMomentTheHostWinsInBothWindows()
        {
            // both counted up from 7 to 8
            Assert.IsFalse(Turn.IsAccepted(true, true, 8, 8), "the host keeps it");
            Assert.IsTrue(Turn.IsAccepted(false, true, 8, 8), "the guest gives way");
            Assert.IsTrue(Turn.IsAccepted(true, false, 8, 8), "the next report of the same turn");
            Assert.IsFalse(Turn.IsAccepted(false, true, 7, 8), "old news");
            Assert.IsTrue(Turn.IsAccepted(true, true, 9, 8), "touched after the host");
            Assert.IsTrue(Turn.IsAccepted(true, true, 1, 254), "the number starts over");
            Assert.IsFalse(Turn.IsAccepted(true, false, 254, 1));
        }

        [Test]
        public void AHoldHasOneHolder()
        {
            var holds = new HoldClaims();
            Assert.IsTrue(holds.Claim(4, Guest));
            Assert.IsTrue(holds.Claim(4, Guest));
            Assert.IsFalse(holds.Claim(4, Host));
            holds.Release(4, Host);
            Assert.AreEqual(Guest, holds.HolderOf(4), "only who has it can give it back");
            holds.Release(4, Guest);
            Assert.IsTrue(holds.Claim(4, Host));
        }

        [Test]
        public void TurnsSurviveTheirSmallForm()
        {
            var random = new System.Random(3);
            float Part() => (float)random.NextDouble() * 2f - 1f;
            for (int i = 0; i < 500; i++)
            {
                var q = new Quaternion(Part(), Part(), Part(), Part()).normalized;
                Assert.Less(Quaternion.Angle(q, Quantize.Rotation(Quantize.Rotation(q))), 0.3f, q.ToString());
            }
            Assert.Less(Quaternion.Angle(Quaternion.identity, Quantize.Rotation(Quantize.Rotation(Quaternion.identity))), 0.15f);
        }

        [Test]
        public void SeveralPropsFitInOneMessage()
        {
            var batch = new Batch<ItemSnapshot>(1234);
            for (int i = 0; !batch.IsFull; i++)
            {
                batch.Add(new ItemSnapshot(i, (byte)(200 + i), new Vector3(i, 1f, -i), Quaternion.Euler(0f, i, 0f), Vector3.right * i * 0.5f, 1234));
            }
            using var writer = new FastBufferWriter(2048, Allocator.Temp);
            writer.WriteNetworkSerializable(batch);
            Assert.Less(writer.Length, 1200, "one packet");
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out Batch<ItemSnapshot> read);
            Assert.AreEqual(Batch<ItemSnapshot>.Most, read.Count);
            Assert.AreEqual(1234, read.Clock);
            var one = read[30];
            Assert.AreEqual(30, one.Index);
            Assert.AreEqual(230, one.Turn);
            Assert.Less((one.Position - new Vector3(30f, 1f, -30f)).magnitude, 0.01f);
            Assert.Less((one.Velocity - Vector3.right * 15f).magnitude, 0.1f);
        }

        [Test]
        public void WhatRestedStaysWhereItWasUntilItMovesAgain()
        {
            var track = new SnapshotTrack<ItemSnapshot>();
            track.Add(At(1f, Vector3.zero, Vector3.zero), 1.0);
            track.Add(At(6f, Vector3.right * 0.2f, Vector3.right * 4f), 6.0);
            Assert.IsTrue(track.Sample(5.9, 0.1f, 0.15f, 2.5f, out _, out _, out _, out var early));
            Assert.AreEqual(0f, early.x, 0.01f, "nothing was heard of it because it stood still");
            track.Sample(6.1, 0.1f, 0.15f, 2.5f, out _, out _, out _, out var there);
            Assert.AreEqual(0.2f, there.x, 0.02f);
        }

        [Test]
        public void TheClockIsPutRightWithoutAJerk()
        {
            var clock = new PeerClock();
            double last = double.NaN, slowest = 9.0, fastest = 0.0;
            for (int i = 0; i < 600; i++)
            {
                double now = 10.0 + i / 60.0, onTheWay = i < 120 ? 0.2 : 0.05;      // the connection becomes quicker
                if (i % 2 == 0)
                {
                    clock.Hear((ushort)((now - onTheWay) * 1000.0), now);
                }
                double shown = clock.PlayTime(now, 0.1f);
                if (!double.IsNaN(last))
                {
                    slowest = System.Math.Min(slowest, (shown - last) * 60.0);
                    fastest = System.Math.Max(fastest, (shown - last) * 60.0);
                }
                last = shown;
            }
            Assert.Greater(slowest, 0.9);
            Assert.Less(fastest, 1.1);
            Assert.AreEqual(10.0 + 599 / 60.0 - 0.15, last, 0.01);
        }

        [TestCase(20.0)]
        [TestCase(40.0)]
        [TestCase(300.0)]
        public void TheClockStillFitsAfterALongSilence(double silence)
        {
            var clock = new PeerClock();
            clock.Hear(1000, 101.0);
            double at = clock.Hear((ushort)(ulong)((1.0 + silence) * 1000.0 % 65536.0), 101.0 + silence);
            Assert.AreEqual(1.0 + silence, at, 0.001);
            Assert.AreEqual(1.0 + silence - 0.1, clock.PlayTime(101.0 + silence, 0.1f), 0.01);
        }

        private static ItemSnapshot At(float seconds, Vector3 position, Vector3 velocity)
        {
            return new ItemSnapshot(0, 0, position, Quaternion.identity, velocity, (ushort)(seconds * 1000f));
        }
    }
}
