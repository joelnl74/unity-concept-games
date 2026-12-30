using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Plays from the start of the scene to the pause menu with one device and nothing else: walk, grab, swing on, drop,
    /// pick up and throw, call the cart, drive, brake, get out. Nothing is teleported and no game method is called.
    /// </summary>
    public class InputRunTests
    {
        InputStage stage;
        TestHands hands;

        SandboxGame Game => stage.Game;
        OrangutanController Ape => stage.Ape;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            Time.captureFramerate = 60;
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WholeRunWithTheControllerOnly()
        {
            hands = new PadHands(stage, InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>());
            yield return Run();
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WholeRunWithKeyboardAndMouseOnly()
        {
            hands = new KeyHands(stage, InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>());
            yield return Run();
        }

        IEnumerator Run()
        {
            yield return InputStage.Until(() => Ape.State == ApeState.Ground, 5f);
            Assert.AreEqual(ApeState.Ground, Ape.State);
            var from = Ape.transform.position;

            // to the nearest hold that can be reached from the street
            var grip = Game.Level.Grips.Where(g => g.Position.y - from.y is > 1.5f and < 4.2f).OrderBy(g => Flat(g.Position - from).magnitude).First();
            yield return WalkTo(() => grip.Position, () => Ape.Target != null, 40f);
            Assert.Greater(Flat(Ape.transform.position - from).magnitude, 0.5f, "It did not walk");
            Assert.IsNotNull(Ape.Target, "No hold in reach near " + grip.Name);
            Log("walked " + Flat(Ape.transform.position - from).magnitude.ToString("0.0") + " m, going for " + Ape.Target.Name);

            // grab
            int grabs = Ape.GrabCount;
            yield return hands.Traverse();
            yield return InputStage.Until(() => Ape.State == ApeState.Swing, 3f);
            Assert.AreEqual(ApeState.Swing, Ape.State, "No grab");
            yield return InputStage.Until(() => Ape.GrabCount > grabs, 0.5f);       // counted at the first step of the swing
            Assert.AreEqual(grabs + 1, Ape.GrabCount);

            // swing, with the direction held, and on to another one
            hands.Move(Vector2.up);
            yield return InputStage.Until(() => Ape.StateTime > 0.6f && Ape.Target != null, 4f);
            Assert.AreEqual(ApeState.Swing, Ape.State);
            if (Ape.Target != null)
            {
                yield return hands.Traverse();
                yield return InputStage.Until(() => Ape.GrabCount == grabs + 2, 3f);
                Log("second grab: " + (Ape.GrabCount == grabs + 2));
            }
            hands.Move(Vector2.zero);

            // drop
            if (Ape.State != ApeState.Swing)
            {
                yield return InputStage.Until(() => Ape.State == ApeState.Ground, 5f);
                yield return hands.Traverse();
                yield return InputStage.Until(() => Ape.State == ApeState.Swing, 3f);
            }
            Assert.AreEqual(ApeState.Swing, Ape.State, "Nothing to drop from");
            yield return hands.Drop();
            yield return null;
            Assert.AreEqual(ApeState.Air, Ape.State, "Drop does not let go");
            yield return InputStage.Until(() => Ape.State == ApeState.Ground, 6f);
            yield return InputStage.Until(() => false, 0.5f);
            Assert.AreEqual(ApeState.Ground, Ape.State);

            // pick something up and throw it
            var prop = Game.Level.Props.Where(p => !p.IsBlower && p.Belonging == null && Mathf.Abs(p.Centre.y - Ape.transform.position.y) < 1.2f).OrderBy(p => (p.Centre - Ape.Centre).magnitude).First();
            yield return WalkTo(() => prop.Centre, () => Ape.NearProp != null && !Ape.NearCart, 40f);
            Assert.IsNotNull(Ape.NearProp, "Did not get to " + prop.name);
            yield return hands.Interact();
            yield return null;
            Assert.IsNotNull(Ape.Carried, "Nothing in the hand");
            yield return InputStage.Until(() => false, 0.4f);
            var thrown = Ape.Carried;
            yield return hands.Use();
            yield return null;
            Assert.IsNull(Ape.Carried, "Not thrown");
            Assert.Greater(thrown.Body.linearVelocity.magnitude, 3f);

            // the cart comes when called
            yield return hands.CallCart();
            yield return InputStage.Until(() => false, 1f);
            Assert.Less(Flat(Game.Cart.transform.position - Ape.transform.position).magnitude, 20f, "The cart did not come");
            yield return WalkTo(() => Game.Cart.SeatPosition, () => Ape.NearCart, 30f);
            Assert.IsTrue(Ape.NearCart, "Did not get to the cart");
            yield return hands.Interact();
            yield return InputStage.Until(() => Ape.State == ApeState.Cart, 2f);
            Assert.AreEqual(ApeState.Cart, Ape.State);

            // drive, steer, brake, handbrake
            hands.Drive(1f, 0f);
            yield return InputStage.Until(() => Game.Cart.Speed > 4f, 6f);
            float speed = Game.Cart.Speed, heading = Game.Cart.transform.eulerAngles.y;
            Assert.Greater(speed, 4f, "It does not pick up speed");
            hands.Drive(1f, 1f);
            yield return InputStage.Until(() => false, 0.6f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(heading, Game.Cart.transform.eulerAngles.y)), 5f, "It does not steer");
            hands.Drive(-1f, 0f);
            yield return InputStage.Until(() => Game.Cart.Speed < 0.5f, 5f);
            Assert.Less(Game.Cart.Speed, 0.5f, "It does not brake");
            hands.Drive(0f, 0f);
            hands.Handbrake(true);
            yield return InputStage.Until(() => Mathf.Abs(Game.Cart.Speed) < 0.3f, 4f);
            Assert.Less(Mathf.Abs(Game.Cart.Speed), 0.3f, "The handbrake does not hold");
            hands.Handbrake(false);
            Assert.AreEqual(ApeState.Cart, Ape.State);

            // pause and back
            yield return hands.Pause();
            Assert.IsTrue(ConceptRuntime.Paused);
            for (int i = 0; i < 3; i++)
            {
                yield return null;      // the step that was under way
            }
            var frozen = Ape.transform.position;
            hands.Drive(1f, 0f);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.Less((Ape.transform.position - frozen).magnitude, 0.002f, "It drives during a pause");
            hands.Drive(0f, 0f);
            yield return hands.Pause();
            Assert.IsFalse(ConceptRuntime.Paused);
            yield return null;

            // and out again
            yield return hands.Interact();
            yield return InputStage.Until(() => Ape.State != ApeState.Cart, 1f);
            Assert.AreNotEqual(ApeState.Cart, Ape.State, "It cannot get out");
            Assert.AreEqual(hands.Family, stage.Reader.Device);
            Log("done, " + Ape.GrabCount + " grabs, top speed seen " + speed.ToString("0.0") + " m/s");
        }

        void Log(string text) => Debug.Log("[Input] " + hands.Family + ": " + text);

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        /// <summary>Turns the view to the place and holds forwards, as a player does. Hops when something is in the way.</summary>
        IEnumerator WalkTo(System.Func<Vector3> place, System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds, stuck = 0f;
            while (!done() && Time.time < end)
            {
                var to = Flat(place() - Ape.transform.position);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                hands.Turn(Mathf.DeltaAngle(Game.Cam.Yaw, yaw));
                hands.Move(Vector2.up * (to.magnitude < 1.5f ? 0.6f : 1f));
                stuck = Flat(Ape.Velocity).magnitude < 0.4f ? stuck + Time.deltaTime : 0f;
                if (stuck > 0.8f && Ape.State == ApeState.Ground)
                {
                    stuck = 0f;
                    yield return hands.Traverse();
                }
                yield return null;
            }
            hands.Move(Vector2.zero);
            hands.Turn(0f);
            yield return null;
        }
    }
}
