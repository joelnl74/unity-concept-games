using System.Collections.Generic;
using NUnit.Framework;
using OrangutanSandbox.Coop;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    public sealed class CoopTrackTests
    {
        private const float Delay = 0.1f, Ahead = 0.15f, Jump = 2.5f;

        private struct Report : ITimedMotion
        {
            public ushort Clock { get; set; }
            public Vector3 Position { get; set; }
            public Vector3 Velocity { get; set; }
        }

        private static Report At(double seconds, Vector3 position, Vector3 velocity)
        {
            return new Report { Clock = (ushort)((long)(seconds * 1000.0) & ushort.MaxValue), Position = position, Velocity = velocity };
        }

        private static Vector3 Path(double t) => new Vector3(Mathf.Sin((float)t * 3f) * 1.2f, 0f, (float)t * 4f);
        private static Vector3 Speed(double t) => new Vector3(Mathf.Cos((float)t * 3f) * 3.6f, 0f, 4f);

        // 30 reports a second, 80 to 90 ms on the way, every 50th lost, and the clock starts over in between
        [Test]
        public void ItFollowsThePathOverABadConnection()
        {
            var track = new SnapshotTrack<Report>();
            var random = new System.Random(5);
            var arrive = new List<(double at, Report report)>();
            const double begin = 63.0;
            for (double t = 0; t < 8.0; t += 1.0 / 30.0)
            {
                if (random.NextDouble() > 0.02)
                {
                    arrive.Add((begin + t + 0.08 + random.NextDouble() * 0.01, At(begin + t, Path(t), Speed(t))));
                }
            }
            int next = 0;
            float worst = 0f, fastest = 0f;
            Vector3? last = null;
            for (double now = begin + 0.5; now < begin + 8.0; now += 1.0 / 60.0)
            {
                for (; next < arrive.Count && arrive[next].at <= now; next++)
                {
                    track.Add(arrive[next].report, arrive[next].at);
                }
                Assert.IsTrue(track.Sample(now, Delay, Ahead, Jump, out _, out _, out _, out var shown));
                worst = Mathf.Max(worst, (shown - Path(track.PlayTime - begin)).magnitude);
                if (last.HasValue)
                {
                    fastest = Mathf.Max(fastest, (shown - last.Value).magnitude * 60f);
                }
                last = shown;
            }
            Assert.Less(worst, 0.03f, "metres beside the path");
            Assert.Less(fastest, 8f, "5.4 m/s is the real speed; faster is a jerk");
        }

        [Test]
        public void AJumpToAnotherPlaceIsNotASlide()
        {
            var track = new SnapshotTrack<Report>();
            var there = new Vector3(20f, 0f, 0f);
            track.Add(At(1.0, Vector3.zero, Vector3.zero), 1.0);
            track.Add(At(1.1, there, Vector3.zero), 1.1);
            for (double now = 1.1; now < 1.25; now += 0.01)
            {
                track.Sample(now, Delay, Ahead, Jump, out _, out _, out _, out var shown);
                Assert.IsTrue(shown == Vector3.zero || shown == there, shown.ToString());
            }
        }

        [Test]
        public void ItStopsWhenNothingArrives()
        {
            var track = new SnapshotTrack<Report>();
            track.Add(At(1.0, Vector3.zero, Vector3.forward * 10f), 1.0);
            track.Sample(9.0, Delay, Ahead, Jump, out _, out _, out _, out var shown);
            Assert.AreEqual(1.5f, shown.z, 0.001f);
        }

        [Test]
        public void LateAndDoubledReportsAreDropped()
        {
            var track = new SnapshotTrack<Report>();
            Assert.IsTrue(track.Add(At(1.0, Vector3.zero, Vector3.zero), 1.0));
            Assert.IsTrue(track.Add(At(1.1, Vector3.zero, Vector3.zero), 1.1));
            Assert.IsFalse(track.Add(At(1.1, Vector3.zero, Vector3.zero), 1.12));
            Assert.IsFalse(track.Add(At(1.05, Vector3.zero, Vector3.zero), 1.13));
            Assert.AreEqual(2, track.Dropped);
        }

        [Test]
        public void PlacesAndSpeedsSurviveTheirSmallForm()
        {
            var place = new Vector3(-37.512f, 5.623f, 7.204f);
            var speed = new Vector3(9.1f, -22f, 0.4f);
            Quantize.Place(place, out ushort x, out ushort y, out ushort z);
            Assert.Less((Quantize.Place(x, y, z) - place).magnitude, 0.005f);
            Assert.Less((Quantize.Speed(Quantize.Speed(speed)) - speed).magnitude, 0.06f);
            Assert.AreEqual(Vector3.zero, Quantize.Speed(Quantize.Speed(Vector3.zero)), "standing still is exactly that");
            Assert.AreEqual(271.3f, Quantize.Turn(Quantize.Turn(271.3f, 11), 11), 0.1f);
            Quantize.Place(Vector3.one * 1e9f, out x, out _, out _);
            Assert.AreEqual(ushort.MaxValue, x, "clamped");
            Assert.Less(Quantize.Speed(Quantize.Speed(Vector3.one * 1e9f)).magnitude, 60f, "clamped");
        }

        [Test]
        public void TheHostRefusesAThirdPlayerAndOtherBuilds()
        {
            Assert.IsNull(CoopSession.Refusal(true, "", "1|1.0", 0, 2));
            Assert.IsNull(CoopSession.Refusal(false, "1|1.0", "1|1.0", 1, 2));
            StringAssert.Contains("two players", CoopSession.Refusal(false, "1|1.0", "1|1.0", 2, 2));
            StringAssert.Contains("different build", CoopSession.Refusal(false, "2|1.0", "1|1.0", 1, 2));
        }
    }
}
