using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Swinging on one hold as wide as it goes, right over the top. The arms stay out of the head and the free hand never jumps.
    /// Measured on what is drawn, seen from the way it faces.
    /// </summary>
    public sealed class SwingMotionTests
    {
        private const float Skull = 0.165f, ArmHalf = 0.05f;        // m, without the fur
        private const float MostInHead = 0.11f;                    // m; fur against fur
        private const float MostJump = 0.45f;                      // m more or less in one frame than in the one before
        private static readonly int[] Shoulders = { 3, 4 }, Elbows = { 5, 6 }, Hands = { 7, 8 };        // see MotionProbe
        private const int Head = 2;

        private ClimbStage stage;
        private MotionProbe probe;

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
        public IEnumerator ArmsPassTheHeadAndDoNotJump([Values(0, 1, 2, 3)] int style)
        {
            yield return stage.Load();
            Grip hold = stage.Hold("Bar", new Vector3(0f, 5f, 0f));
            stage.Game.Level.Collect();
            yield return ClimbStage.Wait(0.2f);
            stage.Pose.ExternalStyle = style;
            stage.Game.Cam.Yaw = 0f;
            Ape.HangFrom(hold);
            yield return null;
            yield return null;
            probe = MotionProbe.On(Ape);
            float inHead = 0f, jump = 0f;
            string whenHead = "", whenJump = "";
            var places = new Vector3[2];
            var steps = new float[2];
            int frames = 0;
            probe.Drawn += () =>
            {
                Quaternion toFace = Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f));
                Vector3 skull = probe.Place(Head) + probe.World(Head) * new Vector3(0f, 0.06f, 0.05f);
                string now = Ape.State + " after " + Ape.StateTime.ToString("0.00") + " s";
                for (int i = 0; i < 2; i++)
                {
                    float off = Mathf.Min(Distance(skull, probe.Place(Shoulders[i]), probe.Place(Elbows[i])), Distance(skull, probe.Place(Elbows[i]), probe.Place(Hands[i]))) - ArmHalf;
                    if (Skull - off > inHead)
                    {
                        (inHead, whenHead) = (Skull - off, now);
                    }
                    Vector3 place = toFace * (probe.Place(Hands[i]) - Ape.transform.position);
                    float step = (place - places[i]).magnitude;
                    if (frames > 1 && Mathf.Abs(step - steps[i]) > jump)
                    {
                        (jump, whenJump) = (Mathf.Abs(step - steps[i]), now);
                    }
                    (places[i], steps[i]) = (place, step);
                }
                frames++;
            };
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float along = Ape.Velocity.z;
                Ape.ExternalMove = Vector3.forward * (Mathf.Abs(along) < 0.4f ? 1f : Mathf.Sign(along));
                yield return null;
            }
            Debug.Log("[SwingMotion] style " + style + ": arm in head " + inHead.ToString("0.000") + " m, " + whenHead + "; hand jumps " + jump.ToString("0.000") + " m, " + whenJump);
            Assert.AreEqual(ApeState.Swing, Ape.State);
            Assert.Less(inHead, MostInHead, "An arm goes through the head, m, " + whenHead);
            Assert.Less(jump, MostJump, "A hand jumps, m, " + whenJump);
        }

        private static float Distance(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            return (point - from - along * Mathf.Clamp01(Vector3.Dot(point - from, along) / Mathf.Max(along.sqrMagnitude, 1e-6f))).magnitude;
        }
    }
}
