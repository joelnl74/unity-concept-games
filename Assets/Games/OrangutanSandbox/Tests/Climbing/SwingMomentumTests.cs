using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Speed goes into a swing and out of it again without a jump: on a hold that stands still, moves, turns or disappears.
    /// Judged by how far the body really moved in every physics step, not only by the speed the controller reports.
    /// </summary>
    public sealed class SwingMomentumTests
    {
        private const float LargestJump = 3.6f;     // m/s from one physics step to the next: FlightPull plus gravity
        private const float High = 7f;              // m, holds above the floor

        private ClimbStage stage;
        private OrangutanController ape;
        private SwingDiary diary;
        private GameObject mover;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        private IEnumerator Load()
        {
            yield return stage.Load();
            ape = stage.Ape;
            stage.Game.Cam.Yaw = 0f;
            diary = SwingDiary.On(ape);
        }

        /// <summary>From one hold to the next with a well timed release, a second on it, and on to a third.</summary>
        [UnityTest]
        public IEnumerator NoJumpInSpeed([Values("still", "moving", "turning", "disappearing")] string how)
        {
            yield return Load();
            Grip first = stage.Hold("First", new Vector3(0f, High, 0f)), second = Second(how), third = stage.Hold("Third", new Vector3(0f, High + 0.5f, 14f));
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
            ape.HangFrom(first);
            diary.Clear();
            stage.Game.StartCoroutine(Drive(how));
            yield return Pump(1.2f);
            yield return Release(second);
            Assert.AreEqual(ApeState.Swing, ape.State, "It has to catch the second hold");
            Assert.AreEqual(second, ape.Hold);
            int grab = diary.Steps.Count - 1;
            float into = Relative(grab - 1), after = Relative(grab);
            yield return Pump(0.9f);
            if (how == "disappearing")
            {
                Vector3 before = ape.Velocity;
                Object.Destroy(second.gameObject);
                yield return null;
                Assert.AreEqual(ApeState.Air, ape.State, "It falls at once");
                Assert.Less((ape.Velocity - before).magnitude, 1f, "with the speed it had, m/s");
                yield return ClimbStage.Wait(0.3f);
            }
            else
            {
                yield return Release(third);
                yield return ClimbStage.Wait(0.2f);
            }
            Report(how, grab, into, after);
            // above the limit of the swing the arm brakes, and that begins in the first step
            Assert.GreaterOrEqual(after, Mathf.Min(0.95f * into, ape.Tuning.MaxSwingSpeed), "The speed past the hold goes into the swing");
        }

        [UnityTest]
        public IEnumerator PumpingHasALimit()
        {
            yield return Load();
            Grip bar = stage.Hold("Bar", new Vector3(0f, High, 0f));
            stage.Game.Level.Collect();
            ape.HangFrom(bar);
            diary.Clear();
            yield return Pump(6f);
            float top = 0f;
            foreach (SwingDiary.Step step in diary.Steps)
            {
                top = Mathf.Max(top, step.Velocity.magnitude);
            }
            Debug.Log("[Swing] pumped for 6 s: " + SwingDiary.N(top) + " m/s");
            Assert.Greater(top, 7f, "The stick has to build up a swing");
            Assert.Less(top, ape.Tuning.MaxSwingSpeed + 0.6f);
        }

        [UnityTest]
        public IEnumerator DroppingKeepsTheSpeedOfTheHand()
        {
            yield return Load();
            Grip bar = stage.Hold("Bar", new Vector3(0f, High, 0f));
            stage.Game.Level.Collect();
            ape.HangFrom(bar);
            yield return Pump(1.5f);
            yield return ClimbStage.Until(() => ape.Velocity.magnitude > 5f, 2f);
            Vector3 swinging = ape.Velocity;
            ape.PressDrop();
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.Less((ape.Velocity - swinging).magnitude, 0.01f, "m/s");
        }

        [UnityTest]
        public IEnumerator AHoldAboveASlabLetsTheBodyHangInFrontOfIt()
        {
            yield return Load();
            // as on the balcony of the cafe: the hand on the edge, the slab where the body would hang
            stage.Box("Slab", new Vector3(0f, High - 0.9f, 1.5f), new Vector3(8f, 0.5f, 3.4f));
            Grip rail = stage.Hold("Rail", new Vector3(0f, High, 0f));
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
            ape.HangFrom(rail);
            diary.Clear();
            yield return ClimbStage.Wait(0.7f);
            Assert.IsFalse(Physics.CheckSphere(ape.Centre, 0.17f, Layers.World), "It got out of the slab by itself: " + (ape.Centre - rail.Position));
            float top = 0f;
            for (float end = Time.time + 3f; Time.time < end;)
            {
                ape.ExternalMove = Quaternion.Euler(0f, 90f * Mathf.Floor(Time.time * 2f), 0f) * Vector3.forward;
                yield return null;
                Assert.IsFalse(Physics.CheckSphere(ape.Centre, 0.15f, Layers.World), "Never back into it: " + (ape.Centre - rail.Position));
                top = Mathf.Max(top, ape.Velocity.magnitude);
            }
            Assert.AreEqual(ApeState.Swing, ape.State);
            Assert.Less(top, 12f);
        }

        /// <summary>A hop with nowhere to go, and a ceiling right over the head: it bumps against that and falls, instead of being held there.</summary>
        [UnityTest]
        public IEnumerator AHopUnderACeilingFallsAtOnce([Values(-0.28f, -0.1f)] float above)
        {
            yield return Load();
            Grip bar = stage.Hold("Bar", new Vector3(0f, High, 0f));
            stage.Box("Ceiling", new Vector3(0f, High + above + 2f, 0f), new Vector3(8f, 4f, 8f));
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
            ape.HangFrom(bar);
            yield return ClimbStage.Wait(0.8f);
            diary.Clear();
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State != ApeState.Swing, 0.5f);
            Assert.AreEqual(ApeState.Air, ape.State, "It hops");
            yield return ClimbStage.Wait(0.7f);
            float highest = -99f;
            int held = 0;
            foreach (SwingDiary.Step step in diary.Steps)
            {
                held = step.Centre.y > highest ? 0 : held + 1;
                highest = Mathf.Max(highest, step.Centre.y);
                if (step.Centre.y < highest - 0.1f)
                {
                    break;
                }
            }
            Debug.Log("[Swing] " + held + " steps until it has fallen 0.1 m from the ceiling");
            Assert.LessOrEqual(held, 12, "Steps of 0.02 s; falling freely takes 5");
        }

        /// <summary>A grab with something in the way can leave the body too far from the hand. The arm brings it back in a moment.</summary>
        [Test]
        public void AnArmThatIsTooLongIsShortAgainInAMoment()
        {
            OrangutanTuning tuning = ScriptableObject.CreateInstance<OrangutanTuning>();
            Vector3 hand = ClimbStage.Far + Vector3.up * 40f;
            SwingMotor motor = new SwingMotor();
            motor.Take(hand + Vector3.down * 1.9f, Vector3.zero, Vector3.zero);
            float seconds = 0f, before = 1.9f, fastest = 0f;
            while (seconds < 3f && before > tuning.ArmLength + tuning.MaxStretch)
            {
                motor.Step(hand, Vector3.zero, Vector3.zero, Vector3.zero, 0f, tuning.MaxSwingSpeed, tuning, 0.02f);
                float length = (motor.Position - hand).magnitude;
                fastest = Mathf.Max(fastest, (before - length) / 0.02f);
                before = length;
                seconds += 0.02f;
            }
            Object.DestroyImmediate(tuning);
            Debug.Log("[Swing] arm of 1.9 m: " + SwingDiary.N(seconds) + " s, " + SwingDiary.N(fastest) + " m/s");
            Assert.Less(seconds, 0.6f, "s, until the arm has its usual length");
            Assert.Less(fastest, 4f, "m/s, and it is not pulled up with a jerk");
        }

        // ------------------------------------------------------------------ helpers
        private Grip Second(string how)
        {
            Vector3 at = new Vector3(0f, High + 0.3f, 7f);
            if (how != "moving" && how != "turning")
            {
                return stage.Hold("Second", at);
            }
            // turning: the hold goes round an axis two metres beside it
            mover = stage.Thing("Mover", how == "turning" ? at + Vector3.right * 2f : at, stage.Game.Level.transform);
            Rigidbody body = mover.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Grip grip = stage.Thing("Second", at, mover.transform).AddComponent<Grip>();
            grip.transform.position = ClimbStage.Far + at;
            ClimbStage.Support(mover, "swing_mover", SupportMotion.Rigidbody);
            return grip;
        }

        private IEnumerator Drive(string how)
        {
            if (mover == null)
            {
                yield break;
            }
            Rigidbody body = mover.GetComponent<Rigidbody>();
            Vector3 from = body.position;
            float start = Time.fixedTime;
            while (body != null)
            {
                float since = Time.fixedTime - start;
                if (how == "moving")
                {
                    body.MovePosition(from + new Vector3(0.6f, 0f, 1.6f) * since);
                }
                else
                {
                    body.MoveRotation(Quaternion.Euler(0f, 60f * since, 0f));
                }
                yield return new WaitForFixedUpdate();
            }
        }

        private IEnumerator Pump(float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end && ape.State == ApeState.Swing;)
            {
                ape.ExternalMove = (ape.Velocity - ape.HoldVelocity).z < -0.1f ? Vector3.back : Vector3.forward;
                yield return null;
            }
        }

        /// <summary>Goes on pumping, lets go at the best moment and waits for the grab.</summary>
        private IEnumerator Release(Grip to)
        {
            float last = -99f;
            for (float end = Time.time + 3f; Time.time < end && ape.State == ApeState.Swing;)
            {
                float speed = (ape.Velocity - ape.HoldVelocity).z;
                ape.ExternalMove = speed < -0.1f ? Vector3.back : Vector3.forward;
                if (ape.Target == to && speed > 3f && speed < last)
                {
                    ape.ExternalMove = Vector3.forward;
                    ape.PressTraverse();
                    break;
                }
                last = speed;
                yield return null;
            }
            yield return ClimbStage.Until(() => ape.State != ApeState.Reach, 2f);
        }

        private float Relative(int i) => (diary.Steps[i].Velocity - diary.Steps[i].HoldVelocity).magnitude;

        private void Report(string how, int grab, float into, float after)
        {
            var log = new System.Text.StringBuilder("[SwingLog] " + how + ": speed past the hold before the grab " + SwingDiary.N(into) + ", one step later " + SwingDiary.N(after) + " m/s");
            float worst = 0f, saidWorst = 0f;
            int at = 0;
            for (int i = 2; i < diary.Steps.Count; i++)
            {
                SwingDiary.Step a = diary.Steps[i - 1], b = diary.Steps[i];
                float moved = Mathf.Abs(b.Moved.magnitude - a.Moved.magnitude), said = Mathf.Abs(b.Velocity.magnitude - a.Velocity.magnitude);
                if (moved > worst)
                {
                    worst = moved;
                    at = i;
                }
                saidWorst = Mathf.Max(saidWorst, said);
                if (a.State != b.State)
                {
                    log.Append("\n--- " + a.State + " > " + b.State).Append(diary.Lines(i - 4, i + 4));
                }
            }
            log.Append("\nlargest change in one step: moved " + SwingDiary.N(worst) + ", said " + SwingDiary.N(saidWorst) + " m/s, around").Append(diary.Lines(at - 2, at + 1));
            Debug.Log(log.ToString());
            Assert.Less(worst, LargestJump, "m/s in one step, see the log");
            Assert.Less(saidWorst, LargestJump, "m/s in one step, see the log");
        }
    }
}
