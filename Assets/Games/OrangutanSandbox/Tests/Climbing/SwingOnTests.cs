using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>With the button held it swings on from hold to hold by itself. A short press does what it always did.</summary>
    public sealed class SwingOnTests
    {
        private const float High = 7f, Apart = 7f;      // m
        private const float Tap = 0.1f;                 // s

        private ClimbStage stage;
        private OrangutanController ape;
        private SwingDiary diary;
        private KeepMovingMode before;

        private string Where => ape.State + " on " + (ape.Hold != null ? ape.Hold.Name : "nothing") + " at " + (ape.Centre - ClimbStage.Far).ToString("F1") + ", target " + (ape.Target != null ? ape.Target.Name : "none");

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp()
        {
            if (ape != null)
            {
                ape.Input.Options.KeepMoving = before;
            }
            stage.CleanUp();
        }

        private IEnumerator Load(int fps = 60, KeepMovingMode mode = KeepMovingMode.Hold)
        {
            yield return stage.Load(fps);
            ape = stage.Ape;
            before = ape.Input.Options.KeepMoving;
            ape.Input.Options.StopSaving();
            ape.Input.Options.KeepMoving = mode;
            stage.Game.Cam.Yaw = 0f;
            diary = SwingDiary.On(ape);
        }

        private List<Grip> Line(int count, float apart = Apart)
        {
            List<Grip> line = new List<Grip>();
            for (int i = 0; i < count; i++)
            {
                line.Add(stage.Hold("Line " + i, new Vector3(0f, High, i * apart)));
            }
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
            return line;
        }

        private void Hold(bool isDown)
        {
            ape.ExternalTraverse = isDown;
            if (isDown)
            {
                ape.PressTraverse();
            }
        }

        /// <summary>One press, held: five catches, a sixth hold with nothing behind it, and off when the button comes up.</summary>
        [UnityTest]
        public IEnumerator FiveCatchesWithOnePress([Values(30, 60, 120)] int fps, [Values(6f, 8.5f)] float apart)
        {
            yield return Load(fps);
            List<Grip> line = Line(6, apart);
            ape.HangFrom(line[0]);
            yield return ClimbStage.Wait(0.4f);
            diary.Clear();
            ape.ExternalMove = Vector3.forward;
            int grabs = ape.GrabCount;
            Hold(true);
            yield return ClimbStage.Until(() => ape.Hold == line[5] && ape.State == ApeState.Swing || ape.State == ApeState.Ground, 12f);
            Assert.AreEqual(line[5], ape.Hold, Where + "\n" + SwingOnReport.Of(diary));
            yield return null;
            Assert.AreEqual(5, ape.GrabCount - grabs, "Every hold once");
            SwingOnReport report = SwingOnReport.Of(diary);
            Debug.Log("[SwingOn] " + fps + " fps, " + apart + " m apart\n" + report);
            Assert.Less(report.LongestHang(1), 0.4f, "It does not wait anywhere\n" + report);
            Assert.Greater(report.Slowest(1), 5f, "It does not stop anywhere\n" + report);
            // nothing ahead: it stays and keeps swinging
            float top = 0f, highest = float.MinValue;
            for (float end = Time.time + 3f; Time.time < end;)
            {
                yield return null;
                Assert.AreEqual(line[5], ape.Hold, "It has to stay on the last one: " + Where);
                top = Mathf.Max(top, ape.Velocity.magnitude);
                highest = end - Time.time < 1.5f ? Mathf.Max(highest, ape.Centre.y) : highest;     // the speed it came with is gone by then
            }
            Assert.Greater(top, 4f, "It keeps swinging");
            Assert.Less(highest, line[5].Position.y, "but not round the hold");
            yield return ClimbStage.Until(() => ape.Velocity.z > 3f, 2f);
            Vector3 speed = ape.Velocity;
            Hold(false);
            yield return null;
            Assert.AreEqual(ApeState.Air, ape.State, "The button is up: it flies off");
            Assert.Less(Mathf.Abs(ape.Velocity.z - speed.z), 2f, "with its own speed");
            yield return ClimbStage.Wait(0.5f);
            Assert.AreNotEqual(ApeState.Swing, ape.State);
        }

        [UnityTest]
        public IEnumerator AShortPressGoesOneHoldFurther([Values(KeepMovingMode.Hold, KeepMovingMode.Off)] KeepMovingMode mode)
        {
            yield return Load(60, mode);
            List<Grip> line = Line(4);
            ape.HangFrom(line[0]);
            yield return ClimbStage.Wait(0.4f);
            ape.ExternalMove = Vector3.forward;
            Hold(true);
            Assert.AreEqual(ApeState.Reach, ape.State, "At once, as always");
            if (mode == KeepMovingMode.Hold)
            {
                yield return ClimbStage.Wait(Tap);
                Hold(false);
            }
            yield return ClimbStage.Wait(3f);
            Assert.AreEqual(line[1], ape.Hold, Where);
        }

        [UnityTest]
        public IEnumerator WithNothingAheadATapHopsAndAHeldButtonStays([Values(true, false)] bool isTap)
        {
            yield return Load();
            Grip only = Line(1)[0];
            ape.HangFrom(only);
            yield return ClimbStage.Wait(0.4f);
            Hold(true);
            yield return ClimbStage.Wait(isTap ? Tap : 1f);
            Assert.AreEqual(ApeState.Swing, ape.State);
            if (!isTap)
            {
                yield break;
            }
            float height = ape.Centre.y;
            Hold(false);
            yield return ClimbStage.Wait(0.3f);
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.Greater(ape.Centre.y, height + 1f, "A hop, as always");
        }

        /// <summary>Held from the ground on: up into the air and onto the first hold ahead, but not onto one at the side.</summary>
        [UnityTest]
        public IEnumerator FromAJumpItCatchesOnlyWhatIsAhead([Values(true, false)] bool isAhead)
        {
            yield return Load();
            stage.Hold("Hold", isAhead ? new Vector3(0f, 3.6f, 9f) : new Vector3(6f, 3.6f, 5f));
            stage.Game.Level.Collect();
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.5f);
            Assert.IsNull(ape.Target, "Set up: out of reach from here");
            Hold(true);
            bool isCaught = false;
            yield return ClimbStage.Until(() => (isCaught |= ape.State == ApeState.Swing) || ape.State == ApeState.Ground && ape.GroundedTime > 0.1f && Time.time > 0f && ape.Centre.z > ClimbStage.Far.z + 6f, 3f);
            Assert.AreEqual(isAhead, isCaught, Where);
        }

        [UnityTest]
        public IEnumerator AHeldButtonNeverTakesAWall()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 3f, 5f), new Vector3(8f, 6f, 1f));
            Physics.SyncTransforms();
            ape.ExternalMove = Vector3.forward;
            Hold(true);
            for (float end = Time.time + 2f; Time.time < end;)
            {
                yield return null;
                Assert.AreNotEqual(ApeState.Climb, ape.State);
            }
        }

        [UnityTest]
        public IEnumerator DroppingEndsIt()
        {
            yield return Load();
            List<Grip> line = Line(5);
            ape.HangFrom(line[0]);
            yield return ClimbStage.Wait(0.4f);
            ape.ExternalMove = Vector3.forward;
            Hold(true);
            yield return ClimbStage.Until(() => ape.Hold == line[2] && ape.State == ApeState.Swing, 6f);
            Assert.AreEqual(line[2], ape.Hold, Where);
            ape.PressDrop();
            for (float end = Time.time + 1f; Time.time < end;)
            {
                yield return null;
                Assert.AreNotEqual(ApeState.Swing, ape.State, "The button is still down, but it was told to drop: " + Where);
            }
        }

        /// <summary>With something in one hand it goes on with the other.</summary>
        [UnityTest]
        public IEnumerator TheHandThatCarriesStaysClosed()
        {
            yield return Load();
            List<Grip> line = Line(5);
            PropItem prop = stage.Game.Level.Props.First(p => !p.IsBlower && !p.Held && !p.IsForSale && p.Belonging == null && p.Body.mass < 3f);
            prop.Body.position = prop.transform.position = ape.Centre + Vector3.forward * 0.6f;
            Physics.SyncTransforms();
            yield return ClimbStage.Until(() => ape.NearProp == prop, 1f);
            ape.PressInteract();
            Assert.AreEqual(prop, ape.Carried, "Set up");
            ape.HangFrom(line[0]);
            yield return ClimbStage.Wait(0.4f);
            ape.ExternalMove = Vector3.forward;
            int side = ape.HandSide;
            Hold(true);
            yield return ClimbStage.Until(() =>
            {
                Assert.AreEqual(side, ape.HandSide, "The same hand takes every hold: " + Where);
                return ape.Hold == line[4] && ape.State == ApeState.Swing;
            }, 10f);
            Assert.AreEqual(line[4], ape.Hold, Where);
            Assert.AreEqual(prop, ape.Carried);
        }
    }
}
