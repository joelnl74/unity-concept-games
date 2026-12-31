using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// A hand or foot on its way to the ground goes round the shoulder or the hip. It never passes through the joint, where the
    /// whole limb would point the other way from one frame to the next. Measured on what is drawn, against the body.
    /// </summary>
    public sealed class LimbTurnTests
    {
        private const float Fastest = 3500f;                                                        // degrees per second; a running stride on flat ground needs 2900 to 3200
        private static readonly int[] Roots = { 3, 4, 9, 10 }, Ends = { 7, 8, 13, 14 };               // see MotionProbe

        private readonly Vector3[] ways = new Vector3[4];
        private ClimbStage stage;
        private MotionProbe probe;
        private float worst;
        private string when;
        private bool isFirst;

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
        public IEnumerator RunningUpASlope([Values(18f, 30f)] float steep)
        {
            yield return stage.Load();
            Time.captureFramerate = 60;
            Quaternion lean = Quaternion.Euler(-steep, 0f, 0f);
            GameObject slope = stage.Box("Slope", lean * Vector3.forward * 6f - lean * Vector3.up * 0.5f, new Vector3(6f, 1f, 12f));
            slope.transform.rotation = lean;
            yield return stage.Stand(new Vector3(0f, 0f, -3f), 0f);
            Watch();
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(1.6f);
            Check("Up a slope of " + steep + " degrees");
        }

        [UnityTest]
        public IEnumerator LandingFromHigh([Values(3f, 10f)] float high, [Values(30, 60, 144)] int rate)
        {
            yield return stage.Load();
            Time.captureFramerate = rate;
            stage.Box("Tower", new Vector3(0f, 0.5f * high, 0f), new Vector3(4f, high, 4f));
            yield return stage.Stand(new Vector3(0f, high, 0f), 0f);
            Watch();
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air, 2f);
            yield return ClimbStage.Until(() => Ape.State != ApeState.Air, 3f);
            probe.Drawn -= Measure;         // from higher up it goes on in a roll, with the legs drawn in
            Check("Down from " + high + " m at " + rate + " a second");
        }

        private void Watch()
        {
            worst = 0f;
            isFirst = true;
            probe = MotionProbe.On(Ape);
            probe.Drawn += Measure;
        }

        private void Measure()
        {
            Quaternion toBody = Quaternion.Inverse(stage.Pose.Visual.rotation);
            for (int n = 0; n < Roots.Length; n++)
            {
                Vector3 way = toBody * (probe.Place(Ends[n]) - probe.Place(Roots[n]));
                float turn = Vector3.Angle(way, ways[n]) / Time.deltaTime;
                if (!isFirst && turn > worst)
                {
                    worst = turn;
                    when = MotionProbe.Names[Ends[n]] + ", " + Ape.State + " after " + Ape.StateTime.ToString("0.00") + " s";
                }
                ways[n] = way;
            }
            isFirst = false;
        }

        private void Check(string what)
        {
            Debug.Log("[LimbTurn] " + what + ": " + worst.ToString("0") + " degrees per second, " + when);
            Assert.Less(worst, Fastest, what + ": a limb whips round, " + when);
        }
    }
}
