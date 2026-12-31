using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Round a narrow corner the camera turns by itself. With real keys, because those count from the view.</summary>
    public class HurriedCameraTests
    {
        private readonly InputStage stage = new();
        private Keyboard keys;
        private Mouse mouse;
        private Vector3 way;            // where it walked when it went into the corner

        [UnitySetUp]
        public IEnumerator Open() => stage.Open();

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        [UnityTest]
        public IEnumerator WayStaysStraightWhileTheCameraHurriesRoundTheBoat()
        {
            yield return GoIntoTheCorner();
            float before = stage.Game.Cam.Yaw, bend = 0f, turned = 0f;
            for (int i = 0; i < 50; i++)
            {
                yield return null;
                bend = Mathf.Max(bend, Vector3.Angle(way, stage.Ape.MoveInput));
                turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle(before, stage.Game.Cam.Yaw)));
            }
            Assert.Greater(turned, 45f, "The camera comes round the corner");
            // the slow drift that always follows the direction of travel turns it a little before the hurry begins
            Assert.Less(bend, 10f, "The way it walks bends with the view");
            stage.Up(keys.dKey);
            yield return null;
            yield return null;
            yield return null;
            Assert.Less(KeptBend, 0.1f, "The stick counts from the view again");
        }

        [UnityTest]
        public IEnumerator WayStaysStraightInAJumpAfterTheCorner()
        {
            yield return GoIntoTheCorner();
            yield return WaitForTheTurn();
            // where nothing can be climbed, or it takes hold of the hull instead of jumping
            yield return InputStage.Until(() => stage.Ape.Offer != TraverseOffer.Climb && stage.Ape.transform.position.x < 80f, 1.5f);
            Assert.AreNotEqual(TraverseOffer.Climb, stage.Ape.Offer, "No room to jump at " + stage.Ape.Centre);
            Assert.Greater(KeptBend, 20f, "The corner is long over");
            yield return stage.Tap(keys.spaceKey);
            yield return InputStage.Until(() => stage.Ape.State != ApeState.Ground, 0.3f);
            Assert.AreEqual(ApeState.Air, stage.Ape.State, "It did not jump");
            yield return AssertStraight("The jump");
        }

        [UnityTest]
        public IEnumerator WayStaysStraightWithSomethingInTheHandAfterTheCorner()
        {
            yield return GoIntoTheCorner();
            yield return WaitForTheTurn();
            yield return PickUp();
            yield return AssertStraight("Picking something up");
        }

        [UnityTest]
        public IEnumerator ThrowAfterTheCornerGoesWhereTheViewPoints()
        {
            yield return GoIntoTheCorner();
            yield return WaitForTheTurn();
            yield return PickUp();
            PropItem thrown = stage.Ape.Carried;
            Vector3 run = stage.Ape.Velocity;
            Vector3 view = Flat(stage.Game.Cam.transform.forward);
            stage.Down(mouse.leftButton);
            yield return InputStage.Until(() => stage.Ape.Carried == null, 0.3f);
            stage.Up(mouse.leftButton);
            Assert.IsNull(stage.Ape.Carried, "Not thrown");
            // it keeps a part of the speed of the run
            Vector3 flight = Flat(thrown.Body.linearVelocity - run * 0.7f);
            Assert.Less(Vector3.Angle(flight, view), 15f, "The throw goes past where the player looks");
        }

        private float KeptBend => Vector3.Angle(stage.Game.Cam.StickForward, stage.Game.Cam.Forward);

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>Down the side of the boat in the shed and round its stern.</summary>
        private IEnumerator GoIntoTheCorner()
        {
            Time.captureFramerate = 60;
            keys = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 5f);
            stage.Ape.Teleport(new Vector3(81.9f, 2.1f, -17.6f));
            stage.Game.Cam.Yaw = 180f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }
            stage.Down(keys.wKey);
            yield return InputStage.Until(() => stage.Ape.transform.position.z < -21.4f, 3f);
            stage.Up(keys.wKey);
            stage.Down(keys.dKey);
            yield return null;
            yield return null;
            yield return null;
            way = stage.Ape.MoveInput;
        }

        private IEnumerator WaitForTheTurn()
        {
            yield return InputStage.Until(() => Vector3.Angle(way, Flat(stage.Game.Cam.transform.right)) > 40f, 1.5f);
            Assert.Greater(Vector3.Angle(way, Flat(stage.Game.Cam.transform.right)), 40f, "The camera comes round the corner");
        }

        private IEnumerator PickUp()
        {
            PropItem thing = stage.Game.Level.Props.First(p => !p.IsBlower && p.Belonging == null && !p.IsForSale && !p.IsShopStock && p.Body.mass < 3f);
            thing.Body.position = thing.transform.position = stage.Ape.Centre + way.normalized * 0.8f;
            thing.Body.linearVelocity = stage.Ape.Velocity;
            yield return InputStage.Until(() => stage.Ape.NearProp != null, 0.3f);
            yield return stage.Tap(keys.eKey);
            yield return InputStage.Until(() => stage.Ape.Carried != null, 0.2f);
            Assert.IsNotNull(stage.Ape.Carried, "Nothing in the hand");
        }

        private IEnumerator AssertStraight(string after)
        {
            float bend = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                bend = Mathf.Max(bend, Vector3.Angle(way, stage.Ape.MoveInput));
            }
            Assert.Less(bend, 12f, after + " turns the run while the key is still held");
        }
    }
}
