using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// How far parts of the orangutan go into each other and into things: arms into the head on a wall, feet and legs into the
    /// bench it vaults, and the seat on the ground when it sits. Measured on the points of the models, every frame.
    /// </summary>
    public class PoseClearanceTests
    {
        // the head is measured as a closed shape round cheeks, ears and fur, so 15 mm is what the shoulders always share with it
        private const float InHead = 0.035f, InHeadForAMoment = 0.055f, InBench = 0.015f;      // m
        private const float HeadSnap = 14f;                         // degrees a frame at 60 frames a second

        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private ClimbStage stage;
        private Transform head;
        private MeshCollider[] skull;
        private MeshFilter[] arms, legs;
        private SphereCollider dot;
        private Quaternion lastHead;
        private float deepest, fastest;
        private string deepestAt, fastestAt, doing;

        private OrangutanController Ape => stage.Ape;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        [UnityTest]
        public IEnumerator ArmsStayOutOfTheHeadOnAWall([Values(-1, 1)] int way)
        {
            yield return stage.Load();
            stage.Box("House", new Vector3(0f, 6f, 2f), new Vector3(24f, 12f, 4f));
            Find();
            yield return stage.Stand(new Vector3(0f, 0f, -0.8f), 0f);
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb && Ape.StateTime > 0.6f, 1.5f);
            Assert.AreEqual(ApeState.Climb, Ape.State);
            List<string> wrong = new List<string>();
            string side = way > 0 ? "right" : "left";
            yield return Watch("up", Vector3.forward, 1.2f, wrong);
            yield return Watch(side, Vector3.right * way, 1.6f, wrong);
            yield return Watch("up and " + side, (Vector3.right * way + Vector3.forward).normalized, 1.2f, wrong);
            yield return Watch("slowly " + side, Vector3.right * (way * 0.5f), 1.6f, wrong);
            yield return Watch("back the other way", Vector3.right * -way, 1f, wrong);
            yield return Watch("resting", Vector3.zero, 1.2f, wrong);
            Ape.Teleport(ClimbStage.Far + new Vector3(0f, 0f, -20f));
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator ArmsStayOutOfTheHeadUnderAnAwning([Values(-1, 1)] int way)
        {
            yield return stage.Load();
            stage.Box("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(12f, 0.1f, 3f)).AddComponent<NotClimbable>();
            stage.Game.Level.Collect();
            Find();
            yield return stage.Stand(new Vector3(0f, 0f, -0.6f), 0f);
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air && Ape.Offer == TraverseOffer.Climb, 1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb, 0.3f);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.5f);
            Assert.IsTrue(Ape.IsHanging);
            List<string> wrong = new List<string>();
            yield return Watch("hanging still", Vector3.zero, 0.6f, wrong);
            yield return Watch("hanging " + (way > 0 ? "right" : "left"), Vector3.right * way, 1.4f, wrong);
            for (int i = 0; i < 4; i++)
            {
                // off again after a rest of any length, and the other way while still going
                yield return Watch("still " + i, Vector3.zero, 0.17f + 0.13f * i, wrong);
                yield return Watch("off " + i, Vector3.right * -way, 0.45f, wrong, InHeadForAMoment);
                yield return Watch("turned " + i, Vector3.right * way, 0.45f, wrong, InHeadForAMoment);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator LegsClearTheBench([Values(0.4f, 0.6f, 0.8f)] float height, [Values(-1, 1)] int hand)
        {
            yield return stage.Load();
            BoxCollider bench = stage.Box("Bench", new Vector3(0f, height * 0.5f, 6f), new Vector3(3f, height, 0.5f)).GetComponent<BoxCollider>();
            Find();
            yield return stage.Stand(new Vector3(0f, 0f, -1f), 0f);
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 2f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer);
            typeof(OrangutanController).GetProperty(nameof(OrangutanController.HandSide))?.GetSetMethod(true)?.Invoke(Ape, new object[] { -hand });       // it changes hands when it starts
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Vault, 0.3f);
            deepest = 0f;
            deepestAt = "";
            List<string> frames = new List<string>();
            int shot = 0;
            for (float end = Time.time + 0.9f; Time.time < end;)
            {
                yield return null;
                float now = 0f;
                string part = "";
                foreach (MeshFilter leg in legs)
                {
                    float into = Inside(leg, bench.bounds);
                    if (into > now)
                    {
                        now = into;
                        part = leg.name;
                    }
                }
                string at = Ape.State + " " + Ape.MoveShare.ToString("0.00") + ", " + (Ape.transform.position.z - bench.bounds.max.z).ToString("0.00") + " m past it, hand " + Ape.HandSide;
                if (now > 0.005f)
                {
                    frames.Add(part + " " + (now * 1000f).ToString("0") + " (" + at + ")");
                }
                if (now > deepest)
                {
                    deepest = now;
                    deepestAt = part + ", " + at;
                }
                if (hand > 0 && Ape.transform.position.z > bench.bounds.center.z - 0.1f && shot < 24 && ++shot % 3 == 0)
                {
                    stage.Picture("vault" + (int)(height * 100f) + "_" + shot.ToString("00"), new Vector3(3.0f, 0.25f, 0f));
                }
            }
            Debug.Log("[Clear] vault " + height + " hand " + hand + ": " + (deepest * 1000f).ToString("0") + " mm, " + deepestAt + "; " + string.Join(", ", frames));
            Assert.Less(deepest, InBench, deepestAt);
        }

        [UnityTest]
        public IEnumerator SitsOnTheGround()
        {
            yield return stage.Load();
            Find();
            MeshFilter seat = Part("Pelvis");
            yield return stage.Stand(new Vector3(30f, 0f, 0f), 0f);
            yield return ClimbStage.Wait(0.8f);
            stage.Pose.Play(IdleAct.Sit);
            yield return ClimbStage.Until(() => stage.Pose.Seated >= 1f, 2f);
            yield return ClimbStage.Wait(0.3f);
            float low = float.MaxValue, high = float.MinValue, limb = float.MaxValue;
            string limbAt = "";
            for (float end = Time.time + 5f; Time.time < end;)
            {
                yield return null;
                float now = Lowest(seat) - ClimbStage.Far.y;
                low = Mathf.Min(low, now);
                high = Mathf.Max(high, now);
                foreach (MeshFilter part in legs)
                {
                    float at = Lowest(part) - ClimbStage.Far.y;
                    if (at < limb)
                    {
                        limb = at;
                        limbAt = part.name;
                    }
                }
            }
            stage.Picture("sit_front", new Vector3(1.0f, 0.2f, -2.6f));
            stage.Picture("sit_side", new Vector3(2.8f, 0.1f, 0f));
            Debug.Log("[Clear] sitting: seat " + (low * 1000f).ToString("0") + " to " + (high * 1000f).ToString("0") + " mm above the ground, lowest of the legs " + (limb * 1000f).ToString("0") + " (" + limbAt + ")");
            Assert.Less(high, 0.02f, "The seat is off the ground, m");
            Assert.Greater(low, -0.03f, "The seat is in the ground, m");
            Assert.Greater(limb, -0.03f, limbAt + " is in the ground, m");
        }

        // ------------------------------------------------------------------ measuring
        private void Find()
        {
            head = Part("Head").transform;
            dot = stage.Thing("Dot", Vector3.down * 210f).AddComponent<SphereCollider>();
            dot.radius = 0.001f;
            dot.isTrigger = true;
            skull = new[] { head.GetComponent<MeshFilter>(), stage.Pose.HeadCrown.GetComponent<MeshFilter>() }.Select(part =>
            {
                MeshCollider shape = stage.Thing("Shape of " + part.name, Vector3.down * 200f).AddComponent<MeshCollider>();
                shape.convex = true;
                shape.isTrigger = true;
                shape.sharedMesh = part.sharedMesh;
                shape.name = part.name;
                return shape;
            }).ToArray();
            arms = new[] { "UpperArmL", "UpperArmR", "ForearmL", "ForearmR", "HandL", "HandR", "HandOpenL", "HandOpenR" }.Select(Part).Where(p => p != null).ToArray();
            legs = new[] { "ThighL", "ThighR", "ShinL", "ShinR", "FootL", "FootR" }.Select(Part).Where(p => p != null).ToArray();
        }

        private MeshFilter Part(string name) => Ape.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(p => p.name == name);

        private IEnumerator Watch(string what, Vector3 move, float seconds, List<string> wrong, float most = InHead)
        {
            doing = what;
            Ape.ExternalMove = move;
            deepest = fastest = 0f;
            deepestAt = fastestAt = "";
            lastHead = Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f)) * head.rotation;
            Dictionary<string, float> parts = new Dictionary<string, float>();
            for (float end = Time.time + seconds, begin = Time.time; Time.time < end;)
            {
                yield return null;
                Quaternion turn = Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f)) * head.rotation;
                float turned = Quaternion.Angle(turn, lastHead);
                lastHead = turn;
                if (turned > fastest)
                {
                    fastest = turned;
                    fastestAt = (Time.time - begin).ToString("0.00") + " s";
                }
                float before = deepest;
                foreach (MeshFilter arm in arms)
                {
                    if (!arm.GetComponent<Renderer>().enabled)
                    {
                        continue;
                    }
                    foreach (MeshCollider bone in skull)
                    {
                        float into = InHeadPart(arm, bone);
                        string key = arm.name + " in " + bone.name;
                        parts[key] = Mathf.Max(into, parts.TryGetValue(key, out float old) ? old : 0f);
                        if (into > deepest)
                        {
                            deepest = into;
                            deepestAt = key + " after " + (Time.time - begin).ToString("0.00") + " s";
                        }
                    }
                }
                if (StyleCapture.Active && deepest > before + 0.004f && deepest > 0.008f)
                {
                    stage.Picture("arm_" + doing.Replace(' ', '_'), new Vector3(0.2f, 0.7f, 1.9f), 52f);
                }
            }
            Debug.Log("[Clear] " + what + ": " + (deepest * 1000f).ToString("0") + " mm, " + deepestAt + "; head turns " + fastest.ToString("0.0") + " degrees a frame at " + fastestAt + "; "
                + string.Join(", ", parts.Where(p => p.Value > 0.001f).OrderByDescending(p => p.Value).Select(p => p.Key + " " + (p.Value * 1000f).ToString("0"))));
            stage.Picture("end_" + doing.Replace(' ', '_'), new Vector3(0.4f, 0.3f, 3.0f));
            if (deepest > most)
            {
                wrong.Add(what + ": " + (deepest * 1000f).ToString("0") + " mm, " + deepestAt);
            }
            if (fastest > HeadSnap)
            {
                wrong.Add(what + ": the head turns " + fastest.ToString("0.0") + " degrees in one frame at " + fastestAt);
            }
        }

        private float InHeadPart(MeshFilter arm, MeshCollider bone)
        {
            Transform from = bone.name == head.name ? head : stage.Pose.HeadCrown.transform;
            Bounds near = from.GetComponent<Renderer>().bounds;
            float depth = 0f;
            if (!arm.GetComponent<Renderer>().bounds.Intersects(near))
            {
                return depth;
            }
            Matrix4x4 toWorld = arm.transform.localToWorldMatrix;
            foreach (Vector3 point in PointsOf(arm.sharedMesh))
            {
                Vector3 spot = toWorld.MultiplyPoint3x4(point);
                if (near.Contains(spot) && Physics.ComputePenetration(dot, spot, Quaternion.identity, bone, from.position, from.rotation, out _, out float into))
                {
                    depth = Mathf.Max(depth, into);
                }
            }
            return depth;
        }

        private float Inside(MeshFilter part, Bounds box)
        {
            float most = 0f;
            Matrix4x4 toWorld = part.transform.localToWorldMatrix;
            if (!part.GetComponent<Renderer>().bounds.Intersects(box))
            {
                return most;
            }
            foreach (Vector3 point in PointsOf(part.sharedMesh))
            {
                Vector3 off = toWorld.MultiplyPoint3x4(point) - box.center;
                Vector3 room = box.extents - new Vector3(Mathf.Abs(off.x), Mathf.Abs(off.y), Mathf.Abs(off.z));
                most = Mathf.Max(most, Mathf.Min(room.x, Mathf.Min(room.y, room.z)));
            }
            return most;
        }

        private float Lowest(MeshFilter part)
        {
            float low = float.MaxValue;
            Matrix4x4 toWorld = part.transform.localToWorldMatrix;
            foreach (Vector3 point in PointsOf(part.sharedMesh))
            {
                low = Mathf.Min(low, toWorld.MultiplyPoint3x4(point).y);
            }
            return low;
        }

        private Vector3[] PointsOf(Mesh mesh)
        {
            if (!points.TryGetValue(mesh, out Vector3[] at))
            {
                points[mesh] = at = mesh.vertices;
            }
            return at;
        }
    }
}
