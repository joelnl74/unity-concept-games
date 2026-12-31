using System.Collections.Generic;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using UnityEditor;
using UnityEditor.SceneManagement;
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

        // A computer that was held up reads what arrived meanwhile at a frame time from before.
        [Test]
        public void ALongFrameDoesNotMakeTheOtherWindowSeemAhead()
        {
            var lag = new FrameLag();
            var clock = new PeerClock();
            const double onTheWay = 0.05, usual = 0.004;
            double Late(double frame, double real)
            {
                clock.Hear((ushort)((real - onTheWay) * 1000.0), frame + lag.At(real, frame));
                return frame - clock.PlayTime(frame, Delay);
            }

            double before = 0.0;
            for (double t = 1.0; t < 3.0; t += 1.0 / 60.0)
            {
                before = Late(t, t + usual);
            }
            for (int n = 0; n < 30; n++)
            {
                Late(3.0, 3.5);         // all in the one frame that took half a second
            }
            for (double t = 3.5; t < 5.0; t += 1.0 / 60.0)
            {
                Assert.AreEqual(before, Late(t, t + usual), 0.02);
            }
        }

        [Test]
        public void ADifferenceThatStaysBecomesTheUsualOne()
        {
            var lag = new FrameLag();
            Assert.AreEqual(0.0, lag.At(1.0, 1.0), 1e-6);
            Assert.AreEqual(0.1, lag.At(2.1, 2.0), 0.021);
            for (double t = 2.0; t < 9.0; t += 0.1)
            {
                lag.At(t + 0.1, t);
            }
            Assert.AreEqual(0.0, lag.At(9.1, 9.0), 1e-6);
        }

        // The clock of a player who comes back with a fresh window may be far behind the one from before.
        [Test]
        public void ANewSenderIsShownInTheirOwnTime()
        {
            var clock = new PeerClock();
            var track = new SnapshotTrack<Report>(clock);
            track.Add(At(50.0, Vector3.zero, Vector3.zero), 100.0);
            track.Sample(100.5, Delay, Ahead, Jump, out _, out _, out _, out _);
            track.Clear();
            clock.Forget();
            track.Add(At(3.0, Vector3.zero, Vector3.right * 10f), 200.0);
            track.Add(At(3.1, Vector3.right, Vector3.right * 10f), 200.1);
            Assert.IsTrue(track.Sample(200.15, Delay, Ahead, Jump, out _, out _, out _, out var shown));
            Assert.AreEqual(0.5f, shown.x, 0.05f, "half way between its first two reports");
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

        // the golf course once lay 60 m outside: there the other player and everything on the grass was shown at the wrong place
        [Test]
        public void EveryPlaceOfTheTownFitsInAMessage()
        {
            const float Margin = 40f;       // a gull flies, and a thrown thing lands, outside the outline
            var scene = EditorSceneManager.OpenScene("Assets/Games/OrangutanSandbox/OrangutanSandbox.unity", OpenSceneMode.Single);
            var wrong = new List<string>();
            var area = Object.FindAnyObjectByType<PlayArea>();
            var outline = (Transform)new SerializedObject(area).FindProperty("outline").objectReferenceValue;
            Assert.Greater(outline.childCount, 2);
            foreach (Transform corner in outline)
            {
                foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
                {
                    Check(corner.name, corner.position + side * Margin, wrong);
                }
            }
            var items = Object.FindObjectsByType<PropItem>();
            Assert.Greater(items.Length, 50);
            foreach (var item in items)
            {
                Check(item.name, item.transform.position, wrong);
            }
            Assert.IsEmpty(wrong, scene.name + ": " + string.Join(", ", wrong));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void Check(string name, Vector3 place, List<string> wrong)
        {
            Quantize.Place(place, out ushort x, out ushort y, out ushort z);
            if ((Quantize.Place(x, y, z) - place).magnitude > 0.01f)
            {
                wrong.Add(name + " " + place);
            }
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
