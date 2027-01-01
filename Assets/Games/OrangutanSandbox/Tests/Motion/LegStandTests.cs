using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// On the ground it walks on its legs. In no gait are they folded up under the belly: the knee stays below the hip, the leg keeps
    /// most of its length in the air too, and shin and foot stay out of the body. Measured on what is drawn.
    /// </summary>
    public sealed class LegStandTests
    {
        private const float KneeUnderHip = 0.08f, LeastLeg = 0.72f;      // metres; share of the length of the leg
        private const float ShinInBody = 0.115f, FootInBody = 0.03f;      // metres; the knee sits in the fur, so a bent shin always starts inside it
        private const float StepUp = 0.16f, StepDeep = 0.35f, FirstStep = 4f;      // metres: the stairs
        private const float FeelUp = 0.2f;                                // metres, more than a step is high
        private const float FootInGround = 0.01f;                         // metres, of the lowest point of the model
        private const float LeastStand = 0.1f;                            // of the time, each foot; it was never on the ground going down a slope
        private static readonly int[] Hips = { 9, 10 }, Knees = { 11, 12 }, Feet = { 13, 14 };      // see MotionProbe

        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private readonly RaycastHit[] under = new RaycastHit[8];
        private readonly List<float> deepest = new List<float>();
        private readonly float[] deep = new float[3];
        private ClimbStage stage;
        private MotionProbe probe;
        private MeshFilter[] legs, torso;
        private MeshCollider[] shapes;
        private SphereCollider dot;
        private float knee, used;
        private int frames, standing;
        private readonly float[] sunk = new float[2];         // in the air, standing
        private readonly string[] sunkAt = new string[2];
        private bool isOnStairs;

        private OrangutanController Ape => stage.Ape;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp()
        {
            Object.DestroyImmediate(probe);
            stage.CleanUp();
        }

        [UnityTest]
        public IEnumerator OnFlatGround([Values(0f, 0.15f, 0.25f, 0.5f, 1f)] float stick)
        {
            yield return stage.Load();
            Find();
            yield return Go("Flat, stick " + stick, Vector3.forward * stick);
        }

        [UnityTest]
        public IEnumerator OnASlope([Values(-20f, 20f)] float steep, [Values(0.25f, 1f)] float stick)
        {
            yield return stage.Load();
            Quaternion lean = Quaternion.Euler(-Mathf.Abs(steep), 0f, 0f);
            GameObject slope = stage.Box("Slope", lean * Vector3.forward * 9f - lean * Vector3.up * 0.5f, new Vector3(8f, 1f, 24f));
            slope.transform.rotation = lean;
            Find();
            Vector3 start = steep > 0f ? lean * Vector3.forward * 2f : lean * Vector3.forward * 18f;
            yield return stage.Stand(start, steep > 0f ? 0f : 180f);
            yield return Go((steep > 0f ? "Up" : "Down") + " a slope, stick " + stick, (steep > 0f ? Vector3.forward : Vector3.back) * stick);
        }

        /// <summary>Toes and heels stay above the ground at any frame rate: flat, on a slope and on stairs.</summary>
        [UnityTest]
        public IEnumerator FeetStayOutOfTheGround([Values(30, 60, 144)] int fps, [Values("flat", "up", "down", "stairs up", "stairs down")] string ground)
        {
            yield return stage.Load();
            Quaternion lean = Quaternion.Euler(ground == "up" || ground == "down" ? -20f : 0f, 0f, 0f);
            stage.Box("Slope", lean * Vector3.forward * 9f - lean * Vector3.up * 0.5f, new Vector3(8f, 1f, 24f)).transform.rotation = lean;
            bool isStairs = isOnStairs = ground.StartsWith("stairs");
            for (int i = 0; i < 40 && isStairs; i++)
            {
                stage.Box("Step", new Vector3(0f, 0.5f * StepUp * (i + 1), FirstStep + StepDeep * (i + 0.5f)), new Vector3(8f, StepUp * (i + 1), StepDeep));
            }
            Find();
            deepest.Clear();
            foreach (float stick in new[] { 0.25f, 0.5f, 1f })
            {
                bool isDown = ground.EndsWith("down");
                Vector3 start = !isDown ? lean * Vector3.forward * 1.5f : isStairs ? new Vector3(0f, 40f * StepUp, FirstStep + 39.5f * StepDeep) : lean * Vector3.forward * 19f;
                yield return stage.Stand(start, isDown ? 180f : 0f);
                Time.captureFramerate = fps;
                Ape.ExternalMove = (isDown ? Vector3.back : Vector3.forward) * stick;
                yield return ClimbStage.Wait(isStairs && !isDown ? 0.9f / stick : 0.5f);
                sunk[0] = sunk[1] = 0f;
                sunkAt[0] = sunkAt[1] = "";
                frames = 0;
                probe = MotionProbe.On(Ape);
                probe.Drawn += MeasureGround;
                yield return ClimbStage.Wait(1.2f);
                probe.Drawn -= MeasureGround;
                Object.DestroyImmediate(probe);
                Debug.Log("[Legs] " + ground + ", stick " + stick + ", " + fps + " fps: in the ground in the air " + (sunk[0] * 1000f).ToString("0") + " mm (" + sunkAt[0] + "), standing " + (sunk[1] * 1000f).ToString("0") + " mm (" + sunkAt[1] + ")");
                Assert.Greater(frames, 0.6f * fps, "It was hardly on the ground");
                deepest.Add(Mathf.Max(sunk[0], sunk[1]));
            }
            Assert.Less(deepest.Max(), FootInGround, "Toes or heel in the ground, m");
        }

        private void MeasureGround()
        {
            if (Ape.State != ApeState.Ground)
            {
                return;
            }
            frames++;
            for (int n = 4; n < 6; n++)
            {
                Mesh mesh = legs[n].sharedMesh;
                if (!points.TryGetValue(mesh, out Vector3[] at))
                {
                    points[mesh] = at = mesh.vertices;
                }
                Matrix4x4 toWorld = legs[n].transform.localToWorldMatrix;
                for (int i = 0; i < at.Length; i += 3)
                {
                    Vector3 spot = toWorld.MultiplyPoint3x4(at[i]);
                    int hits = Physics.RaycastNonAlloc(spot + Vector3.up * FeelUp, Vector3.down, under, FeelUp, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < hits; h++)
                    {
                        float into = (under[h].point.y - spot.y) * under[h].normal.y;
                        if (isOnStairs)
                        {
                            // against the front of a step the way out is back, not up
                            Vector3 place = spot - ClimbStage.Far;
                            into = Mathf.Min(into, place.z - FirstStep - StepDeep * Mathf.Floor(Mathf.Max(place.y + FootInGround, 0f) / StepUp));
                        }
                        int how = stage.Pose.Read((Limb)(n - 2)).IsPlanted ? 1 : 0;
                        if (into > sunk[how] && !under[h].transform.IsChildOf(Ape.transform))
                        {
                            sunk[how] = into;
                            sunkAt[how] = legs[n].name + " frame " + frames + ", point " + at[i].ToString("0.000") + ", toes " + (legs[n].transform.rotation * Vector3.forward).y.ToString("0.00");
                        }
                    }
                }
            }
        }

        private IEnumerator Go(string what, Vector3 way)
        {
            Ape.ExternalMove = way;
            yield return ClimbStage.Wait(0.5f);     // until it is in its stride
            knee = float.MinValue;
            used = float.MaxValue;
            frames = standing = 0;
            System.Array.Clear(deep, 0, deep.Length);
            probe = MotionProbe.On(Ape);
            probe.Drawn += Measure;
            yield return ClimbStage.Wait(1.2f);
            probe.Drawn -= Measure;
            Assert.Greater(frames, 60, "It was hardly on the ground");
            Debug.Log("[Legs] " + what + ": knee at most " + (knee * 1000f).ToString("0") + " mm above the hip, leg used at least " + (used * 100f).ToString("0") + " %, in the body: thigh "
                + (deep[0] * 1000f).ToString("0") + ", shin " + (deep[1] * 1000f).ToString("0") + ", foot " + (deep[2] * 1000f).ToString("0") + " mm; a foot stands " + (50f * standing / frames).ToString("0") + " % of the time");
            Assert.Less(knee, -KneeUnderHip, what + ": the knee is pulled up to the belly");
            Assert.Greater(used, LeastLeg, what + ": the leg is folded up");
            Assert.Less(deep[1], ShinInBody, what + ": the shin is in the belly");
            Assert.Less(deep[2], FootInBody, what + ": the foot is in the belly");
            Assert.Greater(0.5f * standing / frames, LeastStand, what + ": the feet do not touch the ground");
        }

        private void Measure()
        {
            if (Ape.State != ApeState.Ground)
            {
                return;
            }
            frames++;
            for (int i = 0; i < 2; i++)
            {
                Vector3 hip = probe.Place(Hips[i]), bend = probe.Place(Knees[i]), foot = probe.Place(Feet[i]);
                knee = Mathf.Max(knee, bend.y - hip.y);
                used = Mathf.Min(used, (foot - hip).magnitude / ((bend - hip).magnitude + (foot - bend).magnitude));
                standing += stage.Pose.Read((Limb)(2 + i)).IsPlanted ? 1 : 0;
            }
            for (int n = 0; n < legs.Length; n++)
            {
                deep[n / 2] = Mathf.Max(deep[n / 2], Mathf.Max(Inside(legs[n], 0), Inside(legs[n], 1)));
            }
        }

        private void Find()
        {
            dot = stage.Thing("Dot", Vector3.down * 210f).AddComponent<SphereCollider>();
            dot.radius = 0.001f;
            dot.isTrigger = true;
            legs = new[] { "ThighL", "ThighR", "ShinL", "ShinR", "FootL", "FootR" }.Select(Part).ToArray();
            torso = new[] { "Pelvis", "Chest" }.Select(Part).ToArray();
            shapes = torso.Select(part =>
            {
                MeshCollider shape = stage.Thing("Shape of " + part.name, Vector3.down * 200f).AddComponent<MeshCollider>();
                shape.convex = true;
                shape.isTrigger = true;
                shape.sharedMesh = part.sharedMesh;
                return shape;
            }).ToArray();
        }

        private MeshFilter Part(string name) => Ape.GetComponentsInChildren<MeshFilter>(true).First(p => p.name == name);

        private float Inside(MeshFilter leg, int body)
        {
            Transform from = torso[body].transform;
            Bounds near = torso[body].GetComponent<Renderer>().bounds;
            float depth = 0f;
            if (!leg.GetComponent<Renderer>().bounds.Intersects(near))
            {
                return depth;
            }
            Mesh mesh = leg.sharedMesh;
            if (!points.TryGetValue(mesh, out Vector3[] at))
            {
                points[mesh] = at = mesh.vertices;
            }
            Matrix4x4 toWorld = leg.transform.localToWorldMatrix;
            for (int i = 0; i < at.Length; i += 3)
            {
                Vector3 spot = toWorld.MultiplyPoint3x4(at[i]);
                if (near.Contains(spot) && Physics.ComputePenetration(dot, spot, Quaternion.identity, shapes[body], from.position, from.rotation, out _, out float into))
                {
                    depth = Mathf.Max(depth, into);
                }
            }
            return depth;
        }
    }
}
