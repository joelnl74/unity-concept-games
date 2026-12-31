using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>A can of beer in the town: picked up, drunk, crushed and thrown, with the keys and with the controller.</summary>
    public class DrinkTests
    {
        private InputStage stage;
        private TestHands hands;
        private OrangutanPose pose;
        private PropItem can;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private DrinkConfig Steps => can.Drink.Config;
        private bool IsByClip => SandboxGame.Instance.ClipChoice.Drink ?? pose.Clips.IsDrinkClip;
        private float EmptyAt => IsByClip ? pose.Clips.Drink.When(ClipEvent.Empty) : Steps.CrushesAt;
        private float BurpAt => IsByClip ? pose.Clips.Drink.When(ClipEvent.Burp) : Steps.BurpsAt;
        private int LastGulp => (IsByClip ? pose.Clips.Drink.CountOf(ClipEvent.Gulp) : Steps.Gulps) - 1;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            Time.captureFramerate = 60;
            pose = Ape.GetComponent<OrangutanPose>();
            can = Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock);
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        [UnityTest]
        public IEnumerator DrinksWithTheKeysAndThrowsTheEmptyCan()
        {
            hands = new KeyHands(stage, InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>());
            yield return DrinkAndThrow();
        }

        [UnityTest]
        public IEnumerator DrinksWithTheControllerAndThrowsTheEmptyCan()
        {
            hands = new PadHands(stage, InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>());
            yield return DrinkAndThrow();
        }

        /// <summary>The same with the calculated movement, which stays as the fallback.</summary>
        [UnityTest]
        public IEnumerator DrinksAndThrowsWithoutAClip()
        {
            SandboxGame.Instance.ClipChoice.Drink = false;
            hands = new KeyHands(stage, InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>());
            yield return DrinkAndThrow();
        }

        private float GulpAt(int number) => IsByClip ? pose.Clips.Drink.When(ClipEvent.Gulp, number) : Steps.GulpAt(number);

        private IEnumerator DrinkAndThrow()
        {
            yield return PickUp();
            Assert.AreEqual(Interaction.Drink, Ape.Interaction);
            StyleCapture.Shot("drink_prompt_" + hands.Family);
            Transform head = pose.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Head").transform;
            yield return hands.Interact();
            yield return InputStage.Until(() => pose.IsDrinking, 1f);
            Assert.IsTrue(pose.IsDrinking, "It does not drink");
            Assert.AreEqual(IdleAct.Drink, pose.Act);
            float nearest = 9f, tallest = 0f;
            while (pose.IsDrinking)
            {
                yield return null;
                if (!pose.IsDrinking)
                {
                    break;
                }
                if (pose.Drinking.Lift > 0.99f)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(can.Drink.transform.TransformPoint(can.Drink.Middle + Steps.Rim), head.TransformPoint(DrinkContactTests.Lips)));
                    tallest = Mathf.Max(tallest, pose.Upright);
                }
                Assert.AreEqual(Interaction.None, Ape.Interaction, "The key does something else while it drinks");
                Assert.AreEqual(pose.DrinkAge > 0f && pose.DrinkAge >= EmptyAt, can.Drink.IsEmpty, "after " + pose.DrinkAge);
            }
            Debug.Log("[Drink] rim to the lips " + nearest.ToString("0.000") + " m, on two feet " + tallest.ToString("0.0"));
            Assert.IsTrue(can.Drink.IsEmpty);
            Assert.Less(nearest, 0.02f, "The can never comes to the mouth");
            Assert.AreEqual(1f, tallest, 0.01f);
            Assert.AreSame(can, Ape.Carried);
            Assert.AreEqual(Interaction.PutDown, Ape.Interaction, "An empty can is a prop like any other");
            yield return StyleCapture.Wait(0.8f);
            Assert.AreEqual(IdleAct.None, pose.Act);
            Assert.AreEqual(0f, pose.Upright, "It does not go down on all fours again");
            StyleCapture.Shot("drink_empty_" + hands.Family);
            Assert.IsFalse(pose.Drink(), "It drinks from an empty can");

            Vector3 from = can.Centre;
            yield return hands.Use();
            yield return StyleCapture.Wait(0.4f);
            Assert.IsNull(Ape.Carried);
            Assert.Greater(Vector3.Distance(can.Centre, from), 1f, "It was not thrown");
            Assert.IsTrue(can.Drink.IsEmpty);
            can.SendHome();
            Assert.IsFalse(can.Drink.IsEmpty, "Where it belongs there is no new can");
        }

        [UnityTest]
        public IEnumerator PutDownOrWalkedOffHalfwayTheCanIsStillFull()
        {
            hands = new KeyHands(stage, InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>());
            yield return PickUp();
            yield return hands.Interact();
            yield return InputStage.Until(() => pose.DrinkAge > GulpAt(0), 4f);
            Assert.IsTrue(pose.IsDrinking);
            hands.Move(Vector2.up);
            yield return StyleCapture.Wait(0.4f);
            Assert.IsFalse(pose.IsDrinking, "It drinks while it walks");
            Assert.Greater(Ape.Velocity.magnitude, 1f, "Drinking holds it back");
            hands.Move(Vector2.zero);
            Assert.AreSame(can, Ape.Carried);
            Assert.IsFalse(can.Drink.IsEmpty);
            yield return StyleCapture.Wait(1f);

            yield return hands.Interact();
            yield return InputStage.Until(() => pose.DrinkAge > GulpAt(1), 4f);
            Assert.IsTrue(pose.IsDrinking);
            yield return hands.Drop();
            yield return StyleCapture.Wait(0.1f);
            Assert.IsNull(Ape.Carried, "Drop does not put the can down");
            Assert.IsFalse(pose.IsDrinking, "It drinks out of an empty hand");
            Assert.IsFalse(can.Drink.IsEmpty);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(4, pose.Supports, "It is not back on all fours");
        }

        /// <summary>By a townsperson, who holds it until the last moment. In a shared town the news about the new can may come before that.</summary>
        [UnityTest]
        public IEnumerator PutBackEmptyItStandsFullInItsPlace([Values(false, true)] bool isToldEarly)
        {
            Transform hand = new GameObject("Hand").transform;
            hand.position = can.Home + new Vector3(2f, 1f, 0f);
            can.PickUp(hand);
            can.Drink.Empty();
            Vector3 from = can.transform.position;
            Quaternion turned = can.transform.rotation;
            can.PutBack(from, turned, 0.5f);
            if (isToldEarly)
            {
                Vector3 halfway = can.transform.position;
                can.Drink.Show(false);
                Assert.Less(Vector3.Distance(can.transform.position, halfway), 0.01f, "It jumped out of the hand");
            }
            can.PutBack(from, turned, 1f);
            Assert.Less(Vector3.Distance(can.transform.position, can.Home), 0.01f, "It is not where it belongs");
            Assert.IsFalse(can.Drink.IsEmpty || can.Held || can.Handled);
            yield return StyleCapture.Wait(0.5f);
            Assert.Less(Vector3.Distance(can.transform.position, can.Home), 0.05f);
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator EveryCanStandsStillWhereItWasPut()
        {
            PropItem[] cans = Game.Level.Props.Where(p => p.Drink != null).ToArray();
            Assert.GreaterOrEqual(cans.Length, 6);
            yield return StyleCapture.Wait(1f);
            foreach (PropItem one in cans)
            {
                one.Body.WakeUp();
            }
            yield return StyleCapture.Wait(3f);
            foreach (PropItem one in cans)
            {
                Assert.Less(Vector3.Distance(one.transform.position, one.Home), 0.02f, one.name + " moves");
                Assert.Less(Vector3.Angle(one.transform.up, Vector3.up), 2f, one.name + " falls over");
                Assert.IsFalse(one.Drink.IsEmpty);
            }
            Ape.ExternalInput = true;
            foreach (PropItem one in cans)
            {
                Vector3 at = one.transform.position;
                StyleCapture.Frame(at + new Vector3(1.0f, 0.9f, -1.5f), at + Vector3.up * 0.1f, 45f);
                yield return StyleCapture.Wait(0.2f);
                StyleCapture.Shot("place_" + one.name, false);
            }
            StyleCapture.Release();
        }

        /// <summary>Every moment of it from the side and from the front, for looking at.</summary>
        [UnityTest]
        public IEnumerator PicturesOfDrinking()
        {
            Ape.ExternalInput = true;
            yield return StyleCapture.Wait(0.5f);
            Ape.Receive(can);
            yield return StyleCapture.Wait(1f);
            pose.Drink();
            float[] moments = { 0.02f, 0.5f, GulpAt(0), GulpAt(LastGulp), BurpAt + 0.15f, EmptyAt + 0.12f };
            Quaternion facing = Quaternion.Euler(0f, Ape.Facing, 0f);
            for (int i = 0; i < moments.Length; i++)
            {
                float until = moments[i];
                yield return InputStage.Until(() => pose.DrinkAge >= until, 4f);
                Vector3 middle = Ape.transform.position + Vector3.up * 0.75f;
                StyleCapture.Frame(middle + facing * new Vector3(1.1f, 0.35f, 1.7f), middle, 40f);
                StyleCapture.Shot("sip_" + i + "_front", 900, 900, false);
                StyleCapture.Frame(middle + facing * new Vector3(-1.9f, 0.2f, 0.7f), middle, 40f);
                StyleCapture.Shot("sip_" + i + "_side", 900, 900, false);
            }
            StyleCapture.Release();
        }

        private IEnumerator PickUp()
        {
            yield return InputStage.Until(() => Ape.State == ApeState.Ground, 5f);
            // it stands in front of the orangutan in the open street, not up on its cool box
            Quaternion facing = Quaternion.Euler(0f, Ape.Facing, 0f);
            can.transform.position = Ape.transform.position + facing * Vector3.forward * 0.9f + Vector3.up * 0.02f;
            can.Body.position = can.transform.position;
            yield return StyleCapture.Wait(0.5f);
            Assert.AreSame(can, Ape.NearProp, "Something else is nearer");
            yield return hands.Interact();
            yield return InputStage.Until(() => Ape.Carried == can, 1f);
            Assert.AreSame(can, Ape.Carried);
            yield return StyleCapture.Wait(0.4f);
        }
    }
}
