using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>C01: finding the Harbor Cap at the marina, once and for good.</summary>
    public class CosmeticPickupTests
    {
        private CosmeticStage stage;
        private InputStage input;

        private OrangutanController Ape => stage.Ape;
        private SandboxGame Game => stage.Game;
        private bool IsOwned => stage.Cosmetics.Store.Current.Owns(CosmeticStage.CapId);

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (input != null)
            {
                yield return input.Close();
                input = null;
            }
            stage.Close();
        }

        [UnityTest]
        public IEnumerator TheKeyTakesItFromTheGround()
        {
            yield return stage.StandAtCrate();
            Assert.AreSame(stage.Crate, Game.PickupInReach);
            yield return null;
            Assert.AreEqual("Take Harbor Cap", Prompt().text);
            Ape.PressInteract();
            Assert.IsTrue(IsOwned);
            Assert.IsFalse(stage.Crate.IsShown, "The cap is still on the crate");
            Assert.IsTrue(stage.Crate.gameObject.activeInHierarchy, "The crate went as well");
            Assert.AreEqual(MenuScreen.Found, Game.Menus.Screen);
            Assert.IsTrue(ConceptRuntime.Paused, "Alone the clock stands still");
            StringAssert.Contains(CosmeticStage.CapId, File.ReadAllText(stage.Cosmetics.Store.FilePath));
        }

        [UnityTest]
        public IEnumerator TheTraversalKeyNeverTakesIt()
        {
            yield return stage.StandAtCrate();
            Ape.PressTraverse();
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                yield return null;
                Assert.IsFalse(IsOwned);
            }
        }

        [UnityTest]
        public IEnumerator PassingByInTheAirNeverTakesIt()
        {
            Vector3 cap = stage.Crate.Point;
            Ape.Teleport(cap + new Vector3(-1.5f, 1.2f, 0f));
            Ape.Body.linearVelocity = new Vector3(3f, 2f, 0f);
            int near = 0;
            for (float end = Time.time + 1f; Time.time < end && Ape.State != ApeState.Ground;)
            {
                near += Vector3.Distance(Ape.Centre, cap) < stage.Cosmetics.Config.Range ? 1 : 0;
                Ape.PressInteract();
                Assert.IsNull(Game.PickupInReach);
                Assert.IsFalse(IsOwned, "Taken in the state " + Ape.State);
                yield return null;
            }
            Assert.Greater(near, 5, "It did not come close, so this shows nothing");
        }

        [UnityTest]
        public IEnumerator OnlyStandingOnTheGroundCounts()
        {
            FakeOrangutan other = NewOther(stage.Crate.Point - stage.Crate.transform.forward * -1.1f);
            Assert.AreEqual(CollectVerdict.Granted, Check(other));
            foreach (ApeState state in System.Enum.GetValues(typeof(ApeState)))
            {
                other.State = state;
                Assert.AreEqual(state == ApeState.Ground ? CollectVerdict.Granted : CollectVerdict.NotOnGround, Check(other), state.ToString());
            }
            other.State = ApeState.Ground;
            other.StateTime = 0.02f;
            Assert.AreEqual(CollectVerdict.NotOnGround, Check(other), "A touch in passing");
            other.StateTime = 1f;
            other.Facing += 180f;
            Assert.AreEqual(CollectVerdict.LooksAway, Check(other));
            other.Facing -= 180f;
            other.transform.position += stage.Crate.transform.forward * 2f;
            Assert.AreEqual(CollectVerdict.TooFar, Check(other));
            // on the other side of the wall of the shed
            other.transform.position = stage.Crate.Point - stage.Crate.transform.forward * 1.4f;
            other.Facing += 180f;
            Assert.AreEqual(CollectVerdict.Blocked, Check(other));
            Assert.AreEqual(CollectVerdict.UnknownPlacement, CollectRules.Check(other, CosmeticPickup.Find("nowhere"), stage.Cosmetics.Config));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FacingAwayTakesNothing()
        {
            yield return stage.StandAtCrate(1.15f, 150f);
            Ape.PressInteract();
            Assert.IsFalse(IsOwned);
            Assert.IsNull(Game.PickupInReach);
        }

        [UnityTest]
        public IEnumerator WithoutASaveItStaysOnTheCrateAndCanBeTakenAgain()
        {
            yield return stage.StandAtCrate();
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Ape.PressInteract();
                Assert.IsFalse(IsOwned);
                Assert.IsTrue(stage.Crate.IsShown, "It went without being saved");
                Assert.IsFalse(Game.Menus.IsOpen);
                StringAssert.Contains("could not be saved", Game.Hud.Toasts.History[Game.Hud.Toasts.History.Count - 1].Text);
            }
            yield return null;
            Assert.AreSame(stage.Crate, Game.PickupInReach);
            Ape.PressInteract();
            Assert.IsTrue(IsOwned);
            Assert.IsFalse(stage.Crate.IsShown);
        }

        [UnityTest]
        public IEnumerator PressingAgainAndAgainTakesItOnce()
        {
            yield return stage.StandAtCrate();
            for (int i = 0; i < 5; i++)
            {
                Ape.PressInteract();
            }
            Game.Menus.Resume();
            yield return null;
            for (int i = 0; i < 5; i++)
            {
                Ape.PressInteract();
                yield return null;
            }
            Assert.AreEqual(1, stage.Cosmetics.Store.Current.owned.Count);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen, "It was found twice");
        }

        [UnityTest]
        public IEnumerator AfterAReloadItIsStillOwnedAndTheCrateEmpty()
        {
            yield return stage.StandAtCrate();
            Ape.PressInteract();
            Game.Menus.Resume();
            yield return stage.Load();
            Assert.IsTrue(IsOwned);
            Assert.IsFalse(stage.Crate.IsShown);
            Assert.IsNull(stage.Cosmetics.Worn(CosmeticSlot.Head), "Keeping it does not put it on");
            CosmeticStage.Forget();             // somebody else plays
            yield return stage.Load();
            Assert.IsFalse(IsOwned);
            Assert.IsTrue(stage.Crate.IsShown);
        }

        [UnityTest]
        public IEnumerator TwoPlayersBothGetIt()
        {
            FakeOrangutan other = NewOther(stage.Crate.Point + stage.Crate.transform.forward * 1.1f);
            ProfileStore theirs = new ProfileStore(Path.Combine(ProfileStore.Folder, "guest"));
            theirs.Load();
            // what the host does with a request of the guest: it decides, and the guest keeps
            new SoloCollectArbiter(stage.Cosmetics.Config).Ask(new CollectRequest(other, CosmeticStage.CapPlace), (_, verdict) =>
            {
                Assert.AreEqual(CollectVerdict.Granted, verdict);
                theirs.Commit(p => p.Add(stage.Cap.Id));
            });
            Assert.IsTrue(theirs.Current.Owns(CosmeticStage.CapId));
            Assert.IsFalse(IsOwned, "One player's find is not the other's");
            Assert.IsTrue(stage.Crate.IsShown, "It is gone for the player who has not taken it");
            Object.Destroy(other.gameObject);
            yield return stage.StandAtCrate();
            Ape.PressInteract();
            Assert.IsTrue(IsOwned);
        }

        [UnityTest]
        public IEnumerator ASlowHostIsAskedOnceAndMayAnswerLateOrTwice()
        {
            SlowArbiter host = new SlowArbiter();
            stage.Cosmetics.Arbiter = host;
            yield return stage.StandAtCrate();
            Ape.PressInteract();
            Ape.PressInteract();
            yield return null;
            Ape.PressInteract();
            Assert.AreEqual(1, host.Asked.Count);
            Assert.IsFalse(IsOwned, "Not before the answer");
            Assert.IsTrue(stage.Crate.IsShown);
            host.Answer(0, CollectVerdict.TooFar);
            Assert.IsFalse(IsOwned);
            Ape.PressInteract();
            Assert.AreEqual(2, host.Asked.Count, "After a refusal it may be tried again");
            Game.ToggleMenu();                  // the answer comes while a menu is open
            host.Answer(1, CollectVerdict.Granted);
            host.Answer(1, CollectVerdict.Granted);
            Assert.AreEqual(1, stage.Cosmetics.Store.Current.owned.Count);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen, "The menu was taken away");
            StringAssert.Contains("Harbor Cap found", Game.Hud.Toasts.History[Game.Hud.Toasts.History.Count - 1].Text);
        }

        [UnityTest]
        public IEnumerator WithTheKeyboardOnly()
        {
            yield return OpenWithDevices();
            yield return TakeAndEquip(new KeyHands(input, InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>()));
        }

        [UnityTest]
        public IEnumerator WithTheControllerOnly()
        {
            yield return OpenWithDevices();
            yield return TakeAndEquip(new PadHands(input, InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>()));
        }

        [UnityTest]
        public IEnumerator TheCrateIsWhereItShouldBe()
        {
            Assert.AreEqual(1, CosmeticPickup.Placed.Count(p => p.PlacementId == CosmeticStage.CapPlace));
            Vector3 cap = stage.Crate.Point;
            Assert.Greater(cap.y, 0.5f);
            Assert.IsTrue(Physics.Raycast(cap + stage.Crate.transform.forward * 1.2f, Vector3.down, out RaycastHit deck, 2f, Layers.World));
            Assert.IsTrue(deck.transform.IsChildOf(stage.Crate.transform), "In front of it is " + deck.collider.name);
            foreach (PropItem prop in Object.FindObjectsByType<PropItem>())
            {
                Assert.Greater(Vector3.Distance(prop.transform.position, cap), 3f, prop.name + " lies in the way");
            }
            // walking up from the street works: nothing to trip over
            Vector3 from = cap + stage.Crate.transform.forward * 5f;
            yield return stage.StandAt(new Vector3(from.x, 0.3f, from.z), 90f);
            Ape.ExternalMove = -stage.Crate.transform.forward;
            yield return InputStage.Until(() => Game.PickupInReach != null, 4f);
            Assert.IsNotNull(Game.PickupInReach, "It did not get there, it is at " + Ape.transform.position);
        }

        /// <summary>The scene once more, with made-up devices from the start.</summary>
        private IEnumerator OpenWithDevices()
        {
            input = new InputStage();
            yield return input.Open();
            Time.captureFramerate = 60;
            yield return stage.Use(input.Game);
            Ape.ExternalInput = true;
            yield return stage.StandAtCrate();
            Ape.ExternalInput = false;
            yield return null;
        }

        private IEnumerator TakeAndEquip(TestHands hands)
        {
            yield return null;
            yield return hands.Interact();
            yield return null;
            yield return null;
            Assert.IsTrue(IsOwned);
            Assert.AreEqual(MenuScreen.Found, Game.Menus.Screen);
            // the menus hear the device through UI Toolkit, which MenuNavigationTests covers; the events are the same
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Down);
            Assert.AreEqual("foundKeep", UiPress.Focused(stage.Menus).name);
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Down);
            Assert.AreEqual("foundEquip", UiPress.Focused(stage.Menus).name);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            Assert.AreSame(stage.Cap, stage.Cosmetics.Worn(CosmeticSlot.Head));
            Assert.IsFalse(ConceptRuntime.Paused);
        }

        private CollectVerdict Check(IOrangutan who) => CollectRules.Check(who, stage.Crate, stage.Cosmetics.Config);

        private FakeOrangutan NewOther(Vector3 at)
        {
            FakeOrangutan other = new GameObject("Other player").AddComponent<FakeOrangutan>();
            other.transform.position = new Vector3(at.x, stage.Crate.transform.position.y + 0.65f, at.z);
            Vector3 to = stage.Crate.Point - at;
            other.Facing = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            return other;
        }

        private Label Prompt() => Game.Hud.GetComponent<UIDocument>().rootVisualElement.Q<Label>("promptText");
    }
}
