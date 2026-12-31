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

        /// <summary>A body in flight may not be slower than this, m/s, for longer than this many steps of 0.02 s: it would hang in the air.</summary>
        private const float Standing = 1.5f;
        private const int LongestStanding = 5;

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

        /// <summary>
        /// The same flights, and each of them runs into something on the way: it loses most of its speed, or is knocked down or aside.
        /// It goes on to the hold from there, and never stops in the air to wait for the end of its flight.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ABumpNeverStopsItInTheAir()
        {
            yield return Load();
            var log = new StringBuilder("[BumpSurvey]");
            var wrong = new List<string>();
            int flights = 0, worst = 0;
            foreach (Grip grip in game.Level.Grips.ToList())
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    yield return LetGo(grip, turn * 90f);
                    if (ape.State != ApeState.Reach)
                    {
                        continue;
                    }
                    float after = 0.08f + flights / 3 % 3 * 0.08f;
                    int kind = flights % 3;
                    flights++;
                    string to = ape.Hold.Name;
                    yield return ClimbStage.Until(() => ape.State != ApeState.Reach || ape.StateTime > after, 1f);
                    if (ape.State != ApeState.Reach)
                    {
                        continue;
                    }
                    Vector3 v = ape.Body.linearVelocity;
                    ape.Body.linearVelocity = kind == 0 ? v * 0.2f : kind == 1 ? new Vector3(v.x * 0.7f, -10f, v.z * 0.7f) : v * 0.5f + Vector3.Cross(Vector3.up, v) * 0.5f;
                    int from = diary.Steps.Count + 2;
                    yield return ClimbStage.Until(() => ape.State != ApeState.Reach, 2f);
                    bool isCaught = ape.State == ApeState.Swing;
                    yield return ClimbStage.Wait(0.1f);
                    int standing = Standstill(from);
                    worst = Mathf.Max(worst, standing);
                    string line = grip.Name + " > " + to + (isCaught ? "" : " MISSED") + ": " + (kind == 0 ? "stopped" : kind == 1 ? "knocked down" : "knocked aside") + " after " + SwingDiary.N(after) + " s, slow for " + standing + " steps";
                    log.Append('\n').Append(line);
                    if (standing > LongestStanding)
                    {
                        wrong.Add(line);
                    }
                }
            }
            Debug.Log(log.Append("\nflights ").Append(flights).Append(", slow for at most ").Append(worst).Append(" steps, missed ").Append(log.ToString().Split("MISSED").Length - 1).ToString());
            Assert.Greater(flights, 30);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Let go at these moments, the body brushes a beam of the pergola on the way.</summary>
        [UnityTest]
        public IEnumerator ABeamOfThePergolaDoesNotStopIt()
        {
            yield return Load();
            var wrong = new List<string>();
            for (float wait = 1.28f; wait < 1.5f; wait += 0.04f)
            {
                Grip start = game.Level.Grips.First(g => g.Name == "alley_west");
                Vector3 way = game.Level.Grips.First(g => g.Name == "pergola_0").Position - start.Position;
                ape.HangFrom(start);
                game.Cam.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                game.Cam.Pitch = 9f;
                game.Cam.Snap();
                diary.Clear();
                yield return ClimbStage.Until(() =>
                {
                    Vector3 ahead = Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized;
                    ape.ExternalMove = ahead;
                    bool isReady = ape.State == ApeState.Swing && ape.StateTime > wait && (Vector3.Dot(ape.Velocity, ahead) > 1.5f || ape.StateTime > wait + 1.5f);
                    if (isReady && ape.Target != null)
                    {
                        ape.PressTraverse();
                    }
                    return ape.State == ApeState.Swing && ape.Hold.Name == "roof_bakery_0";
                }, 14f);
                string line = "let go after " + SwingDiary.N(wait) + " s: slow for " + Standstill(1) + " steps, ends " + ape.State + " " + (ape.Hold != null ? ape.Hold.Name : "");
                Debug.Log("[Pergola] " + line);
                if (Standstill(1) > LongestStanding || ape.Hold == null || ape.Hold.Name != "roof_bakery_0")
                {
                    wrong.Add(line);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>The most steps in a row in which it was in flight and hardly moved.</summary>
        private int Standstill(int from)
        {
            int now = 0, most = 0;
            for (int i = Mathf.Max(from, 1); i < diary.Steps.Count; i++)
            {
                now = diary.Steps[i].State == ApeState.Reach && diary.Steps[i].Moved.magnitude < Standing ? now + 1 : 0;
                most = Mathf.Max(most, now);
            }
            return most;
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
            int standing = Standstill(release);
            isSmooth = atRelease < LargestAtRelease && atGrab < LargestAtGrab && standing <= LongestStanding;
            return (standing > LongestStanding ? ": STANDS STILL for " + standing + " steps" : "") + ": top " + SwingDiary.N(top) + ", at release " + SwingDiary.N(atRelease) + " (vector " + SwingDiary.N(vectorAtRelease) + "), at grab " + SwingDiary.N(atGrab) + " (vector " + SwingDiary.N(vectorAtGrab) + ")";
        }
    }
}
