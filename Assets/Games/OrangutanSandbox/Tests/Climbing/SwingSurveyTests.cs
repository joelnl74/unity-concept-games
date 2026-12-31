using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Swings on every hold of the real town and flies from it in four directions. Looks for speed out of nowhere, flights that
    /// do not arrive and bodies that hang inside a railing or a slab.
    /// </summary>
    public sealed class SwingSurveyTests
    {
        /// <summary>m/s in one physics step, more or less than the step before, at a release and at a grab.</summary>
        private const float LargestAtRelease = 4f, LargestAtGrab = 6f;

        private SandboxGame game;
        private OrangutanController ape;
        private SwingDiary diary;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        [UnityTest, Timeout(900000)]
        public IEnumerator NobodyHangsInsideAnything()
        {
            yield return Load();
            var log = new StringBuilder("[HoldSurvey]");
            var wrong = new List<string>();
            foreach (Grip grip in game.Level.Grips.ToList())
            {
                foreach (Vector3 way in new[] { Vector3.right, Vector3.forward })
                {
                    ape.HangFrom(grip);
                    diary.Clear();
                    float end = Time.time + 2.6f;
                    while (Time.time < end && ape.State == ApeState.Swing)
                    {
                        Pump(way);
                        yield return null;
                    }
                    float top = 0f, more = 0f;
                    int inside = 0, still = 0;
                    for (int i = 2; i < diary.Steps.Count; i++)
                    {
                        SwingDiary.Step step = diary.Steps[i];
                        top = Mathf.Max(top, step.Moved.magnitude);
                        more = Mathf.Max(more, step.Moved.magnitude - diary.Steps[i - 1].Moved.magnitude);
                        inside += i > 20 && Physics.CheckSphere(step.Centre, 0.1f, Layers.World, QueryTriggerInteraction.Ignore) ? 1 : 0;
                        still += i > 20 && step.Moved.magnitude < 0.15f ? 1 : 0;
                    }
                    string line = grip.Name + (way.x > 0f ? " x" : " z") + ": top " + SwingDiary.N(top) + ", faster by " + SwingDiary.N(more) + ", inside " + inside + ", still " + still + " of " + diary.Steps.Count + " steps";
                    log.Append('\n').Append(line);
                    if (inside > 0 || still > diary.Steps.Count / 3)
                    {
                        wrong.Add(line);
                    }
                }
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryFlightArrivesWithoutAJumpInSpeed()
        {
            yield return Load();
            var log = new StringBuilder("[FlightSurvey]");
            var wrong = new List<string>();
            var numbers = new Dictionary<string, List<float>> { ["top"] = new(), ["release"] = new(), ["grab"] = new(), ["release vector"] = new(), ["grab vector"] = new() };
            int flights = 0;
            foreach (Grip grip in game.Level.Grips.ToList())
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    yield return LetGo(grip, turn * 90f);
                    if (ape.State != ApeState.Reach)
                    {
                        continue;
                    }
                    flights++;
                    string to = ape.Hold.Name;
                    yield return ClimbStage.Until(() => ape.State != ApeState.Reach, 2f);
                    bool isCaught = ape.State == ApeState.Swing;
                    yield return ClimbStage.Wait(0.2f);
                    string line = grip.Name + " > " + to + (isCaught ? "" : " MISSED") + Judge(numbers, isCaught, out bool isSmooth);
                    log.Append('\n').Append(line);
                    if (!isCaught || !isSmooth)
                    {
                        wrong.Add(line);
                    }
                }
            }
            log.Append("\nflights ").Append(flights);
            foreach (KeyValuePair<string, List<float>> number in numbers)
            {
                number.Value.Sort();
                List<float> all = number.Value;
                log.Append("\n" + number.Key + ": median " + SwingDiary.N(all[all.Count / 2]) + ", 95% " + SwingDiary.N(all[all.Count * 95 / 100]) + ", largest " + SwingDiary.N(all[all.Count - 1]));
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private IEnumerator Load()
        {
            Time.captureFramerate = 60;
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            ape.ExternalInput = true;
            diary = SwingDiary.On(ape);
        }

        private void Pump(Vector3 way) => ape.ExternalMove = Vector3.Dot(ape.Velocity, way) < -0.1f ? -way : way;

        /// <summary>Pumps this way and presses the button at the best moment, if there is a hold to go for.</summary>
        private IEnumerator LetGo(Grip from, float yaw)
        {
            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            ape.ExternalMove = Vector3.zero;
            ape.HangFrom(from);
            game.Cam.Yaw = yaw;
            game.Cam.Pitch = 9f;
            game.Cam.Snap();
            diary.Clear();
            float last = -99f;
            for (float end = Time.time + 1.6f; Time.time < end && ape.State == ApeState.Swing;)
            {
                Pump(way);
                yield return null;
                float along = Vector3.Dot(ape.Velocity, way);
                if (ape.Target != null && !ape.CartTargeted && ape.StateTime > 0.5f && along > 2f && along < last)
                {
                    ape.ExternalMove = way;
                    ape.PressTraverse();
                    yield break;
                }
                last = along;
            }
        }

        /// <summary>The vectors also hold what the arc itself turns in a step: 2.4 m/s at 10.5 m/s on an arm of 0.92 m.</summary>
        private string Judge(Dictionary<string, List<float>> numbers, bool isCaught, out bool isSmooth)
        {
            int release = -1, grab = -1;
            float top = 0f, atRelease = 0f, atGrab = 0f, vectorAtRelease = 0f, vectorAtGrab = 0f;
            List<SwingDiary.Step> steps = diary.Steps;
            for (int i = 1; i < steps.Count; i++)
            {
                release = steps[i].State == ApeState.Reach && steps[i - 1].State == ApeState.Swing ? i : release;
                grab = steps[i].State == ApeState.Swing && steps[i - 1].State == ApeState.Reach ? i : grab;
            }
            for (int i = 1; i < steps.Count; i++)
            {
                float change = Mathf.Abs(steps[i].Moved.magnitude - steps[i - 1].Moved.magnitude), vector = (steps[i].Moved - steps[i - 1].Moved).magnitude;
                top = i >= release ? Mathf.Max(top, steps[i].Moved.magnitude) : top;
                if (i >= release && i <= release + 3)
                {
                    atRelease = Mathf.Max(atRelease, change);
                    vectorAtRelease = Mathf.Max(vectorAtRelease, vector);
                }
                if (grab >= 0 && i >= grab - 1 && i <= grab + 3)
                {
                    atGrab = Mathf.Max(atGrab, change);
                    vectorAtGrab = Mathf.Max(vectorAtGrab, vector);
                }
            }
            numbers["top"].Add(top);
            numbers["release"].Add(atRelease);
            numbers["release vector"].Add(vectorAtRelease);
            if (isCaught)
            {
                numbers["grab"].Add(atGrab);
                numbers["grab vector"].Add(vectorAtGrab);
            }
            isSmooth = atRelease < LargestAtRelease && atGrab < LargestAtGrab;
            return ": top " + SwingDiary.N(top) + ", at release " + SwingDiary.N(atRelease) + " (vector " + SwingDiary.N(vectorAtRelease) + "), at grab " + SwingDiary.N(atGrab) + " (vector " + SwingDiary.N(vectorAtGrab) + ")";
        }
    }
}
