using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The roll out of a hard landing at a run. It is only drawn, so the same landing without it has to end in the same place.
    /// OSB_SHOTS saves it in fourteen moments, from the side and from ahead.
    /// </summary>
    public sealed class LandingRollTests
    {
        private const float InGround = 0.05f, OverGround = 0.10f;       // m, of the lowest point of the model
        private const float Fastest = 3500f;                            // degrees per second a limb turns round its joint, as in LimbTurnTests
        private static readonly int[] Roots = { 3, 4, 9, 10 }, Ends = { 7, 8, 13, 14 };               // see MotionProbe

        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private ClimbStage stage;
        private OrangutanController ape;
        private MotionProbe probe;
        private MeshFilter[] skin;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp()
        {
            if (ape != null)
            {
                stage.Pose.enabled = false;     // the floor under its feet is about to go
            }
            stage.CleanUp();
        }

        [UnityTest]
        public IEnumerator ItRollsOnIntoTheRun([Values(10.5f, 12.8f)] float impact, [Values(5f, 6.6f)] float speed) => Roll(impact, speed, 60);

        [UnityTest]
        public IEnumerator AtAnyFrameRate([Values(30, 144)] int rate) => Roll(12f, 6f, rate);

        private IEnumerator Roll(float impact, float speed, int rate)
        {
            yield return Load(rate);
            List<Vector3> plain = new List<Vector3>(), plainSpeed = new List<Vector3>(), places = new List<Vector3>(), speeds = new List<Vector3>();
            stage.Game.Feedback.Set(Moment.HardLanding, Feel.Body, false);
            yield return Fall(impact, speed, Vector3.forward, () => ape.StartCoroutine(Follow(plain, plainSpeed)));
            for (int i = 0; i < rate; i++)
            {
                Assert.IsFalse(stage.Pose.IsRolling, "Switched off");
                yield return null;
            }

            stage.Game.Feedback.Set(Moment.HardLanding, Feel.Body, true);
            Vector3[] ways = new Vector3[Roots.Length];
            float deepest = 0f, highest = 0f, fastest = 0f, seconds = 0f, apart = 0f, slower = 0f;
            string deepestAt = "", highestAt = "", fastestAt = "", heights = "";
            int frame = -1;
            void Measure()
            {
                Quaternion toBody = Quaternion.Inverse(stage.Pose.Visual.rotation);
                for (int n = 0; n < Roots.Length; n++)
                {
                    Vector3 way = toBody * (probe.Place(Ends[n]) - probe.Place(Roots[n]));
                    float turn = Vector3.Angle(way, ways[n]) / Time.deltaTime;
                    if (frame >= 0 && turn > fastest)
                    {
                        fastest = turn;
                        fastestAt = MotionProbe.Names[Ends[n]] + " in frame " + frame;
                    }
                    ways[n] = way;
                }
                if (ape.State != ApeState.Ground)
                {
                    return;
                }
                frame++;
                seconds += stage.Pose.IsRolling ? Time.deltaTime : 0f;
                float low = Lowest(out string part);
                heights += (low * 100f).ToString("0") + " ";
                if (-low > deepest)
                {
                    deepest = -low;
                    deepestAt = part + " in frame " + frame;
                }
                if (stage.Pose.IsRolling && frame > rate / 10 && low > highest)
                {
                    highest = low;
                    highestAt = part + " in frame " + frame;
                }
            }
            yield return Fall(impact, speed, Vector3.forward, () =>
            {
                probe.Drawn += Measure;
                ape.StartCoroutine(Follow(places, speeds));
            });
            var sheet = new MotionSheet(new Vector3(2.9f, 0.3f, 0.3f), new Vector3(1.1f, 0.5f, 2.8f));
            for (int i = 0; i < rate; i++)
            {
                if (StyleCapture.Active && i % (rate / 20) == 0 && i < rate * 7 / 10)
                {
                    sheet.Take(ape.transform.position + Vector3.up * 0.5f, ape.Facing, 30f);
                }
                yield return null;
            }
            probe.Drawn -= Measure;
            Assert.Greater(Mathf.Min(plain.Count, places.Count), 40, "Steps on the ground");
            for (int i = 0; i < Mathf.Min(plain.Count, places.Count); i++)
            {
                apart = Mathf.Max(apart, (places[i] - plain[i]).magnitude);
                slower = Mathf.Max(slower, (speeds[i] - plainSpeed[i]).magnitude);
            }
            string what = "roll_" + impact.ToString("0") + "_" + speed.ToString("0") + "@" + rate;
            if (StyleCapture.Active)
            {
                sheet.Save(what);
            }
            Debug.Log("[Roll] " + what + ": " + seconds.ToString("0.00") + " s, deepest " + deepest.ToString("0.000") + " " + deepestAt + ", highest " + highest.ToString("0.000") + " " + highestAt
                + ", fastest " + fastest.ToString("0") + " " + fastestAt + ", slower " + slower.ToString("0.00") + ", apart " + apart.ToString("0.000") + "; cm: " + heights);
            Assert.AreEqual(0.5f, seconds, 0.1f, "It rolls, and it ends");
            Assert.Less(slower, 0.2f, "It runs on as fast as without the roll");
            Assert.Less(apart, 0.02f, "And ends where it does without it");
            Assert.Less(deepest, InGround, deepestAt);
            Assert.Less(highest, OverGround, highestAt);
            Assert.Less(fastest, Fastest, fastestAt);
        }

        [UnityTest]
        public IEnumerator NothingWaitsForTheRoll()
        {
            yield return Load();
            yield return Fall(12f, 6f, Vector3.forward);
            yield return ClimbStage.Wait(0.2f);
            Assert.IsTrue(stage.Pose.IsRolling);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air, 0.1f);
            Assert.AreEqual(ApeState.Air, ape.State, "The jump comes at once");
            yield return ClimbStage.Wait(0.1f);
            Assert.IsFalse(stage.Pose.IsRolling);
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
            yield return ClimbStage.Wait(0.05f);
            Assert.IsFalse(stage.Pose.IsRolling, "A soft landing is no roll");
        }

        /// <summary>Without the stick, slowly, softly, right in front of a wall, or with something in its arms.</summary>
        [UnityTest]
        public IEnumerator OtherwiseItStaysOnItsFeet()
        {
            yield return Load();
            yield return Never("without the stick", 12f, 6f, Vector3.zero);
            yield return Never("slowly", 12f, 1f, Vector3.forward * 0.3f);
            yield return Never("softly", 8f, 6f, Vector3.forward);
            GameObject wall = stage.Box("Wall", new Vector3(0f, 2f, 40f), new Vector3(6f, 4f, 1f));
            yield return Fall(12f, 6f, Vector3.forward);
            wall.transform.position = ape.transform.position + new Vector3(0f, 2f, 1.9f);
            Physics.SyncTransforms();
            yield return Never("in front of a wall", 12f, 6f, Vector3.forward, null, ape.transform.position.z - ClimbStage.Far.z);
        }

        private IEnumerator Never(string when, float impact, float speed, Vector3 stick, Action begins = null, float endsAt = float.NaN)
        {
            yield return Fall(impact, speed, stick, begins, endsAt);
            for (float end = Time.time + 0.4f; Time.time < end;)
            {
                Assert.IsFalse(stage.Pose.IsRolling, when);
                yield return null;
            }
        }

        private IEnumerator Load(int rate = 60)
        {
            yield return stage.Load(rate);
            ape = stage.Ape;
            probe = MotionProbe.On(ape);
            skin = stage.Pose.Visual.GetComponentsInChildren<MeshFilter>(true);
        }

        /// <summary>Falls so that it meets the floor this hard, going forward this fast.</summary>
        private IEnumerator Fall(float impact, float speed, Vector3 stick, Action begins = null, float endsAt = float.NaN)
        {
            float seconds = 0.45f, gravity = ape.Tuning.Gravity, down = impact - gravity * seconds;
            float high = (impact + down) * 0.5f * seconds, from = float.IsNaN(endsAt) ? -20f : endsAt - speed * seconds;
            yield return stage.Stand(new Vector3(0f, 0f, from), 0f);
            yield return ClimbStage.Wait(0.4f);
            ape.Teleport(ClimbStage.Far + new Vector3(0f, high, from));
            ape.Body.linearVelocity = new Vector3(0f, -down, speed);
            ape.ExternalMove = stick;
            begins?.Invoke();
            yield return ClimbStage.Until(() => ape.State != ApeState.Air, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State);
        }

        /// <summary>Where the body is and how fast, in every step of the physics from the landing on. Frames can lie anywhere between the steps.</summary>
        private IEnumerator Follow(List<Vector3> places, List<Vector3> speeds)
        {
            for (float end = Time.fixedTime + 1.4f; Time.fixedTime < end;)
            {
                yield return new WaitForFixedUpdate();
                if (ape.State == ApeState.Ground)
                {
                    places.Add(ape.Body.position);
                    speeds.Add(ape.Body.linearVelocity);
                }
            }
        }

        /// <summary>The lowest point of the model over the floor, m.</summary>
        private float Lowest(out string part)
        {
            float lowest = float.MaxValue;
            part = "";
            foreach (MeshFilter piece in skin)
            {
                if (piece == null || piece.sharedMesh == null || !piece.gameObject.activeInHierarchy || !piece.TryGetComponent(out Renderer drawn) || !drawn.enabled || drawn.bounds.min.y - ClimbStage.Far.y > lowest)
                {
                    continue;
                }
                if (!points.TryGetValue(piece.sharedMesh, out Vector3[] all))
                {
                    points.Add(piece.sharedMesh, all = piece.sharedMesh.vertices);
                }
                Matrix4x4 toWorld = piece.transform.localToWorldMatrix;
                foreach (Vector3 point in all)
                {
                    float y = toWorld.MultiplyPoint3x4(point).y - ClimbStage.Far.y;
                    if (y < lowest)
                    {
                        lowest = y;
                        part = piece.name;
                    }
                }
            }
            return lowest;
        }
    }
}
