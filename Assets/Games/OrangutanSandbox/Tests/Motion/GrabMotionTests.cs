using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// From the ground into a hold: the reaching hand closes on the hold together with the body instead of jumping there,
    /// and the body gets going gradually, so that head and the hand with a can do not jump in the first frame.
    /// Measured on what is drawn, 60 frames a second, seen from the way it faces.
    /// </summary>
    public sealed class GrabMotionTests
    {
        private const float MostOntoHold = 0.1f;            // m the hand moves in the world in the frame of the grab
        private const float MostCanHand = 0.09f;            // m in one frame, seen from the body
        private const float MostHead = 11.5f;               // degrees in one frame
        private const float FirstOfAll = 0.6f;              // the first frame turns the body less than this share of the fastest one
        private const int Head = 2, HandL = 7, HandR = 8;   // see MotionProbe

        private ClimbStage stage;

        private OrangutanController Ape => stage.Ape;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        [UnityTest]
        public IEnumerator NothingJumpsOnTheWayUpToAHold([Values(1.6f, 2.4f, 3.2f)] float away)
        {
            yield return stage.Load();
            stage.Hold("Bar", new Vector3(0f, 2.9f, 0f));
            stage.Game.Level.Collect();
            yield return stage.Stand(new Vector3(0f, 0f, -away), 0f);
            stage.Game.Cam.Yaw = 0f;
            Ape.Receive(stage.Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock && !p.Held));
            yield return ClimbStage.Wait(0.8f);
            MotionProbe probe = MotionProbe.On(Ape);
            var turns = new List<float>();
            Quaternion body = default, head = default;
            Vector3 can = default, free = default;
            float mostHead = 0f, mostCan = 0f, ontoHold = -1f;
            bool isFirst = true, wasSwinging = false;
            probe.Drawn += () =>
            {
                Quaternion facing = Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f));
                Quaternion bodyNow = facing * stage.Pose.Visual.rotation, headNow = facing * probe.World(Head);
                Vector3 canNow = facing * (probe.Place(HandR) - Ape.transform.position), freeNow = probe.Place(HandL);
                bool isSwinging = Ape.State == ApeState.Swing;
                if (!isFirst)
                {
                    turns.Add(Quaternion.Angle(body, bodyNow));
                    mostHead = Mathf.Max(mostHead, Quaternion.Angle(head, headNow));
                    mostCan = Mathf.Max(mostCan, (canNow - can).magnitude);
                    ontoHold = isSwinging && !wasSwinging ? (freeNow - free).magnitude : ontoHold;
                }
                isFirst = false;
                wasSwinging = isSwinging;
                (body, head, can, free) = (bodyNow, headNow, canNow, freeNow);
            };
            yield return null;
            Ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, Ape.State);
            turns.Clear();
            yield return ClimbStage.Wait(1f);
            Object.DestroyImmediate(probe);
            float first = turns[0], fastest = turns.Take(12).Max();
            Debug.Log("[Grab] " + away + " m: onto the hold " + ontoHold.ToString("0.000") + " m, hand with the can " + mostCan.ToString("0.000") + " m, head " + mostHead.ToString("0.0")
                + " degrees, body first " + first.ToString("0.0") + " of at most " + fastest.ToString("0.0"));
            Assert.GreaterOrEqual(ontoHold, 0f, "It never got there: " + Ape.State);
            Assert.Less(ontoHold, MostOntoHold, "The hand jumps onto the hold, m");
            Assert.Less(mostCan, MostCanHand, "The hand with the can jumps, m");
            Assert.Less(mostHead, MostHead, "The head jerks, degrees");
            Assert.Less(first, FirstOfAll * fastest, "It gets going with a jerk, degrees");
        }
    }
}
