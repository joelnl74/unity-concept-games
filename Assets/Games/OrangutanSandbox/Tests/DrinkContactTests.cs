using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The can at the lips in normal play, measured on the drawn models: the rim touches the mouth and neither can nor hand goes into the
    /// face, from the first move until the empty can is crushed, wherever the player looks. With OSB_SHOTS it saves close pictures.
    /// </summary>
    public class DrinkContactTests
    {
        private const float DeepestCan = 0.01f, DeepestHand = 0.02f, WidestGap = 0.02f, HandOffCan = 0.02f;     // m
        private const int LookEvery = 6;        // frames
        /// <summary>The line of the mouth on the skin, from the pivot of the head.</summary>
        public static readonly Vector3 Lips = new Vector3(0f, 0.018f, 0.316f);

        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private OrangutanPose pose;
        private PropItem can;
        private MeshFilter head, hand;
        private List<MeshFace> face;

        private static SandboxGame Game => SandboxGame.Instance;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return StyleCapture.Load();
            pose = Game.Ape.GetComponent<OrangutanPose>();
            can = Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock);
            MeshFilter[] parts = pose.GetComponentsInChildren<MeshFilter>().Where(m => m.TryGetComponent(out Renderer r) && r.enabled).ToArray();
            head = parts.First(m => m.name == "Head");
            hand = parts.First(m => m.name == "HandR");
            face = MeshFace.Of(head.sharedMesh);
            Assert.Less(MeshFace.Nearest(face, Lips), 0.015f, "the lips of the test are not on the face, m");
            Assert.That(MeshFace.Depth(face, Lips + Vector3.back * 0.02f), Is.InRange(0.01f, 0.021f), "the measuring is blind: 2 cm behind the lips is inside the head");
            Assert.AreEqual(0f, MeshFace.Depth(face, Lips + Vector3.forward * 0.03f), "the measuring is wrong: in front of the lips is outside the head");
            yield return StyleCapture.Wait(0.5f);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.captureFramerate = 0;
            StyleCapture.Release();
            yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheRimRestsOnTheLipsWhereverItLooks([Values(false, true)] bool isClip)
        {
            Game.ClipChoice.Drink = isClip;
            var wrong = new List<string>();
            yield return Round("ahead", 0f, 0f, 0f, false, wrong);
            yield return Round("up", 0f, 40f, 0f, false, wrong);
            yield return Round("down", 0f, -40f, 0f, false, wrong);
            yield return Round("left", -55f, 0f, 0f, false, wrong);
            yield return Round("right", 55f, 0f, 0f, false, wrong);
            yield return Round("turning", 0f, 0f, 55f, false, wrong);
            yield return Round("after a walk", 0f, 0f, 0f, true, wrong);
            yield return WalkOff(0f, wrong);
            yield return WalkOff(-55f, wrong);
            yield return WalkOff(55f, wrong);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Drinks a whole can while the player looks this way: aside, up, and swinging to and fro so far, degrees.</summary>
        private IEnumerator Round(string name, float aside, float up, float swing, bool walksFirst, List<string> wrong)
        {
            OrangutanController ape = Game.Ape;
            can.Drink.Refill();
            if (ape.Carried == null)
            {
                ape.Receive(can);
            }
            Look(aside, up);
            if (walksFirst)
            {
                ape.ExternalMove = Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward;
                yield return StyleCapture.Wait(0.7f);
                ape.ExternalMove = Vector3.zero;
            }
            else
            {
                yield return StyleCapture.Wait(1f);
            }
            Assert.IsTrue(pose.Drink(), name + ": it does not drink");
            yield return InputStage.Until(() => pose.IsDrinking, 2f);
            Assert.IsTrue(pose.IsDrinking, name + ": it does not start");
            float deepest = 0f, deepAt = 0f, handDeep = 0f, widest = 0f, wideAt = 0f, nearest = 1f, rimDeep = 0f, handOff = 0f;
            int taken = 0;
            for (int frame = 0; pose.IsDrinking; frame++)
            {
                Look(aside + swing * Mathf.Sin(3f * pose.DrinkAge), up);
                yield return null;
                if (pose.IsDrinking && frame % LookEvery == 0)
                {
                    float age = pose.DrinkAge, deep = Deepest(can.Drink.Look.GetComponent<MeshFilter>());
                    if (deep > deepest)
                    {
                        deepest = deep;
                        deepAt = age;
                    }
                    handDeep = Mathf.Max(handDeep, Deepest(hand));
                    if (pose.Drinking.Lift > 0.999f)
                    {
                        float gap = Gap();
                        handOff = Mathf.Max(handOff, HandToCan());
                        rimDeep = Mathf.Max(rimDeep, deep);
                        nearest = Mathf.Min(nearest, gap);
                        if (gap > widest)
                        {
                            widest = gap;
                            wideAt = age;
                        }
                    }
                }
                DrinkConfig steps = can.Drink.Config;
                bool isClip = Game.ClipChoice.Drink == true;
                float[] moments = isClip ? new[] { Gulp(0), Gulp(1), pose.Clips.Drink.When(ClipEvent.Empty) + 0.1f } : new[] { steps.GulpAt(0), steps.GulpAt(1), steps.GulpAt(steps.Gulps - 1), steps.CrushesAt + 0.1f };
                if (taken < moments.Length && pose.DrinkAge >= moments[taken])
                {
                    Near((isClip ? "clip_" : "") + name.Replace(' ', '_') + "_" + taken++);
                }
            }
            Debug.Log("[Lips] " + (Game.ClipChoice.Drink == true ? "clip, " : "") + name + ": can " + Mm(deepest) + " mm in the head at " + deepAt.ToString("0.00") + " s, " + Mm(rimDeep) + " mm while it gulps; rim " + Mm(nearest) + " to " + Mm(widest)
                + " mm from the lips; hand " + Mm(handDeep) + " mm in the head and " + Mm(handOff) + " mm from the can");
            if (deepest > DeepestCan)
            {
                wrong.Add(name + ": the can is " + Mm(deepest) + " mm in the head after " + deepAt.ToString("0.00") + " s");
            }
            if (handDeep > DeepestHand)
            {
                wrong.Add(name + ": the hand is " + Mm(handDeep) + " mm in the head");
            }
            if (handOff > HandOffCan)
            {
                wrong.Add(name + ": the can floats " + Mm(handOff) + " mm in front of the hand");
            }
            if (widest > WidestGap)
            {
                wrong.Add(name + ": the rim is " + Mm(widest) + " mm away from the lips after " + wideAt.ToString("0.00") + " s");
            }
        }

        /// <summary>When it gulps for this time, from 0, whichever way it drinks.</summary>
        private float Gulp(int number) => Game.ClipChoice.Drink == true ? pose.Clips.Drink.When(ClipEvent.Gulp, number) : can.Drink.Config.GulpAt(number);

        /// <summary>Breaks off in the middle of a gulp by walking.</summary>
        private IEnumerator WalkOff(float side, List<string> wrong)
        {
            OrangutanController ape = Game.Ape;
            can.Drink.Refill();
            Look(side, 0f);
            yield return StyleCapture.Wait(1f);
            Assert.IsTrue(pose.Drink());
            yield return InputStage.Until(() => pose.DrinkAge > Gulp(1), 4f);
            ape.ExternalMove = Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward;
            float deepest = 0f, handDeep = 0f, handOff = 0f, jump = 0f;
            Vector3 before = pose.transform.InverseTransformPoint(can.transform.position);
            for (float end = Time.time + 0.6f; Time.time < end;)
            {
                yield return null;
                deepest = Mathf.Max(deepest, Deepest(can.Drink.Look.GetComponent<MeshFilter>()));
                handDeep = Mathf.Max(handDeep, Deepest(hand));
                handOff = Mathf.Max(handOff, HandToCan());
                Vector3 now = pose.transform.InverseTransformPoint(can.transform.position);
                jump = Mathf.Max(jump, (now - before).magnitude);
                before = now;
            }
            ape.ExternalMove = Vector3.zero;
            Debug.Log("[Lips] " + (Game.ClipChoice.Drink == true ? "clip, " : "") + "walking off in a gulp, looking " + side + " aside: can " + Mm(deepest) + " mm, hand " + Mm(handDeep) + " mm in the head, the hand " + Mm(handOff) + " mm off the can; the can moves at most " + Mm(jump) + " mm in one frame");
            Assert.IsFalse(pose.IsDrinking, "It drinks while it walks");
            if (deepest > DeepestCan || handDeep > DeepestHand)
            {
                wrong.Add("walking off, looking " + side + " aside: can " + Mm(deepest) + " mm, hand " + Mm(handDeep) + " mm in the head");
            }
        }

        private static string Mm(float metres) => (metres * 1000f).ToString("0");

        /// <summary>Where the player looks, and with that the head.</summary>
        private void Look(float aside, float up)
        {
            Game.Cam.enabled = false;       // it would turn back by itself
            Game.Cam.Yaw = Game.Ape.Facing + aside;
            Game.Cam.Pitch = -up;
        }

        private Vector3[] PointsOf(Mesh mesh)
        {
            if (!points.TryGetValue(mesh, out Vector3[] at))
            {
                points[mesh] = at = mesh.vertices.Distinct().ToArray();
            }
            return at;
        }

        private float Deepest(MeshFilter part)
        {
            Matrix4x4 toHead = head.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Bounds skull = head.sharedMesh.bounds;
            float deep = 0f;
            foreach (Vector3 point in PointsOf(part.sharedMesh))
            {
                Vector3 p = toHead.MultiplyPoint3x4(point);
                if (skull.Contains(p))
                {
                    deep = Mathf.Max(deep, MeshFace.Depth(face, p));
                }
            }
            return deep;
        }

        /// <summary>From the lips to the nearest point of the can.</summary>
        private float Gap()
        {
            var look = can.Drink.Look.GetComponent<MeshFilter>();
            Matrix4x4 toHead = head.transform.worldToLocalMatrix * look.transform.localToWorldMatrix;
            return PointsOf(look.sharedMesh).Min(point => (toHead.MultiplyPoint3x4(point) - Lips).magnitude);
        }

        /// <summary>From the side of the can to the nearest point of the hand. 0 when it holds it.</summary>
        private float HandToCan()
        {
            var look = can.Drink.Look.GetComponent<MeshFilter>();
            Bounds shape = look.sharedMesh.bounds;
            Matrix4x4 toCan = look.transform.worldToLocalMatrix * hand.transform.localToWorldMatrix;
            return PointsOf(hand.sharedMesh).Min(point => Mathf.Sqrt(shape.SqrDistance(toCan.MultiplyPoint3x4(point))));
        }

        private void Near(string name)
        {
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(head.transform.forward, Vector3.up));
            Vector3 middle = head.transform.position + facing * new Vector3(0f, 0.03f, 0.18f);
            StyleCapture.Frame(middle + facing * new Vector3(-1.5f, 0.05f, 0.1f), middle, 32f);
            StyleCapture.Shot("lips_" + name + "_side", 800, 800, false);
            StyleCapture.Frame(middle + facing * new Vector3(-0.7f, 0.15f, 1.3f), middle, 32f);
            StyleCapture.Shot("lips_" + name + "_front", 800, 800, false);
        }
    }
}
