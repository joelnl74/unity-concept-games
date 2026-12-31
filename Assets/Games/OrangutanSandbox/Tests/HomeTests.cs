using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using ConceptGames;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The treehouse as a home, in its own test scene: building, choosing, storing, and all of it again after loading.</summary>
    public class HomeTests
    {
        private const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/TreehouseHomeCourse.unity";
        private const int Rack = 0, Ramp = 1, Lift = 2, Yard = 0, Corner = 1;

        private CosmeticStage stage;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private TreehouseHome Home => TreehouseHome.Placed;
        private HomePage Page => Home.Page;
        private VisualElement Root => Page.GetComponent<UIDocument>().rootVisualElement;
        private Button Confirm => Root.Q<Button>("homeConfirm");
        private string Prompt => Game.Hud.GetComponentInChildren<UIDocument>().rootVisualElement.Q<Label>("promptText").text;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            CosmeticStage.Forget();
            yield return Load();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            PanelShot.Release();
            stage.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnUpgradeIsBuiltAtTheBoardAndStandsThereTheNextTime()
        {
            Give(100);
            Assert.IsFalse(Built(Rack).activeSelf);
            yield return OpenPage();
            Assert.IsTrue(ConceptRuntime.Paused, "Alone the clock stands still");
            Assert.IsTrue(Built(Rack).activeSelf, "It is not shown before it is built");
            Assert.AreEqual("Build for 60", Confirm.text);
            UiPress.Submit(Confirm);
            Assert.AreEqual("Built", Confirm.text);
            Assert.IsFalse(Confirm.enabledSelf, "It could be paid twice");
            Assert.AreEqual(HomeResult.Already, Home.Buy(Home.Catalog.Upgrades[Rack]));
            Assert.AreEqual(40, Game.Wallet.Coins);
            Game.ToggleMenu();
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.IsTrue(Built(Rack).activeSelf);

            yield return Load();
            Assert.IsTrue(Built(Rack).activeSelf, "It is gone after loading");
            Assert.IsFalse(Built(Ramp).activeSelf);
            Assert.AreEqual(40, Game.Wallet.Coins);
        }

        [UnityTest]
        public IEnumerator WhatWasOnlyLookedAtIsGoneAgainAndTheCameraIsBack()
        {
            yield return OpenPage();
            Vector3 eye = Game.Cam.Cam.transform.position;
            yield return CosmeticStage.Settle(0.6f);
            Assert.Greater(Vector3.Distance(eye, Game.Cam.Cam.transform.position), 0.5f, "The camera does not show it");
            Assert.AreEqual("Build for 60", Confirm.text);
            Assert.IsFalse(Confirm.enabledSelf);
            StringAssert.Contains("60 more coins", Page.Status);
            UiPress.Move(Root, NavigationMoveEvent.Direction.Next);
            UiPress.Move(Root, NavigationMoveEvent.Direction.Right);
            Assert.IsTrue(Look(Yard, 1).activeSelf);
            Assert.IsFalse(Look(Yard, 0).activeSelf);
            UiPress.Cancel(Root);
            Game.ToggleMenu();          // Escape comes a second time, from the input code
            yield return null;
            Assert.IsFalse(Page.IsOpen);
            Assert.IsFalse(Game.Menus.IsOpen, "The pause menu opened behind it");
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.IsTrue(Game.Cam.enabled);
            Assert.IsFalse(Built(Rack).activeSelf);
            Assert.IsTrue(Look(Yard, 0).activeSelf);
            Assert.IsFalse(Look(Yard, 1).activeSelf);
        }

        [UnityTest]
        public IEnumerator EverythingIsReachedWithTheArrowKeysAndNothingLosesTheFocus()
        {
            Give(500);
            yield return OpenPage();
            Assert.AreEqual("homeTile0", Focused);
            Move(NavigationMoveEvent.Direction.Left, "homeTile0");
            Move(NavigationMoveEvent.Direction.Right, "homeTile1");
            Move(NavigationMoveEvent.Direction.Down, "homeTile2");
            Move(NavigationMoveEvent.Direction.Down, "homeConfirm");
            Move(NavigationMoveEvent.Direction.Right, "homeLeave");
            Move(NavigationMoveEvent.Direction.Left, "homeConfirm");
            Move(NavigationMoveEvent.Direction.Down, "homeTab0");
            Move(NavigationMoveEvent.Direction.Right, "homeTab1");
            Move(NavigationMoveEvent.Direction.Right, "homeTab2");
            Move(NavigationMoveEvent.Direction.Right, "homeTab0");
            Move(NavigationMoveEvent.Direction.Up, "homeConfirm");
            Move(NavigationMoveEvent.Direction.Up, "homeTile0");
            UiPress.Submit(UiPress.Focused(Root));      // Enter on a tile builds it
            Assert.IsTrue(Home.Keeper.Save.Has(Home.Catalog.Upgrades[Rack].Id));
            Move(NavigationMoveEvent.Direction.Down, "homeTile2");
            Move(NavigationMoveEvent.Direction.Down, "homeConfirm");
            UiPress.Submit(Confirm);
            yield return CosmeticStage.Settle();
            Assert.IsTrue(Home.Keeper.Save.Has(Home.Catalog.Upgrades[Lift].Id));
            Assert.AreEqual("homeTile2", Focused, "The button is off now and cannot keep the focus");
            Move(NavigationMoveEvent.Direction.Down, "homeLeave");
            UiPress.Submit(Root.Q<Button>("homeLeave"));
            Assert.IsFalse(Page.IsOpen);
        }

        [UnityTest]
        public IEnumerator AChosenLookIsThereTheNextTime()
        {
            yield return OpenPage();
            UiPress.Move(Root, NavigationMoveEvent.Direction.Previous);
            Assert.AreEqual("In use", Confirm.text);
            UiPress.Move(Root, NavigationMoveEvent.Direction.Down);
            Assert.AreEqual("Use this", Confirm.text);
            UiPress.Submit(Confirm);
            Assert.AreEqual("In use", Confirm.text);
            Game.ToggleMenu();
            Assert.IsTrue(Look(Corner, 2).activeSelf);
            yield return Load();
            Assert.IsTrue(Look(Corner, 2).activeSelf);
            Assert.IsFalse(Look(Corner, 0).activeSelf);
            Assert.IsTrue(Look(Yard, 0).activeSelf);
        }

        [UnityTest]
        public IEnumerator EquipmentIsHungUpAndTakenDownAfterLoading([Values(0, 1, 2)] int which)
        {
            Build(Rack);
            HomeHook hook = Home.Hooks[which];
            PropItem prop = Prop(hook);
            Vector3 place = prop.Home;
            Ape.Receive(prop);
            yield return StandAt(Built(Rack).transform, hook.transform.localPosition.x);
            StringAssert.StartsWith("Hang up the " + hook.Gear.DisplayName, Prompt);
            Assert.IsTrue(Game.TryShop(Ape));
            Assert.IsNull(Ape.Carried);
            Assert.IsTrue(hook.IsFull);
            Assert.Less(Vector3.Distance(prop.transform.position, place), 0.3f, "The real one is not back in its place");
            StyleCapture.Shot("home_rack_" + which);

            yield return Load();
            hook = Home.Hooks[which];
            Assert.IsTrue(hook.IsFull, "It is gone after loading");
            Assert.IsNull(Ape.Carried);
            yield return StandAt(Built(Rack).transform, hook.transform.localPosition.x);
            StringAssert.StartsWith("Take the " + hook.Gear.DisplayName, Prompt);
            Assert.IsTrue(Game.TryShop(Ape));
            Assert.AreSame(Prop(hook), Ape.Carried);
            Assert.IsFalse(hook.IsFull);
            yield return Load();
            Assert.IsFalse(Home.Hooks[which].IsFull);
        }

        /// <summary>The boathouse sells buckets. A paid one that is hung up is for sale again, and the rack gives out the one of the town.</summary>
        [UnityTest]
        public IEnumerator ABoughtBucketOnTheRackIsNotTwoBuckets()
        {
            Build(Rack);
            HomeHook hook = Home.Hooks[2];
            PropItem bought = Game.Level.Props.First(p => p.Definition == hook.Gear.Prop && p.IsShopStock);
            Assert.IsTrue(bought.IsForSale);
            Ape.Receive(bought);
            yield return StandAt(Built(Rack).transform, hook.transform.localPosition.x);
            Assert.IsTrue(Game.TryShop(Ape));
            Assert.IsTrue(hook.IsFull);
            yield return Until(() => bought.IsForSale, 3f);
            Assert.IsTrue(Game.TryShop(Ape));
            Assert.IsFalse(hook.IsFull);
            Assert.AreNotSame(bought, Ape.Carried);
            Assert.IsFalse(Ape.Carried.IsShopStock, "It was taken from the shop without paying");
        }

        [UnityTest]
        public IEnumerator WhenItCannotBeSavedNothingIsPaidBuiltOrPutAway()
        {
            Give(100);
            Build(Rack);
            HomeHook hook = Home.Hooks[0];
            Ape.Receive(Prop(hook));
            yield return StandAt(Built(Rack).transform, hook.transform.localPosition.x);
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.IsTrue(Game.TryShop(Ape));
            }
            Assert.IsNotNull(Ape.Carried, "It is lost");
            Assert.IsFalse(hook.IsFull);
            yield return OpenPage();
            UiPress.Move(Root, NavigationMoveEvent.Direction.Right);
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                UiPress.Submit(Confirm);
            }
            Assert.AreEqual("Try again", Confirm.text);
            StringAssert.Contains("could not be saved", Page.Status);
            Assert.AreEqual(100, Game.Wallet.Coins);
            UiPress.Submit(Confirm);
            Assert.AreEqual(10, Game.Wallet.Coins);
        }

        [UnityTest]
        public IEnumerator TheHomeOfTheHostIsShownAndTheOwnSaveStaysAsItIs()
        {
            Build(Ramp);
            string before = System.IO.File.ReadAllText(Game.Cosmetics.Store.FilePath);
            HomeSave host = new HomeSave();
            host.Add(Home.Catalog.Upgrades[Rack].Id);
            host.Add("home.from_a_later_version");
            host.variants.Add(new PlacedItem(Home.Catalog.Spots[Corner].Id, Home.Catalog.Spots[Corner].Variants[1].Id));
            host.stored.Add(new PlacedItem(Home.Hooks[1].Id, Home.Hooks[1].Gear.Id));
            Home.ShowHost(host);
            Assert.IsTrue(Built(Rack).activeSelf && !Built(Ramp).activeSelf && Look(Corner, 1).activeSelf && Home.Hooks[1].IsFull);
            yield return StandAt(Built(Rack).transform, 0f);
            Assert.IsFalse(Game.TryShop(Ape), "The guest takes something from the rack of the host");
            yield return StandAt(Home.transform.Find("Board"), 0f);
            Assert.AreEqual(HomeUse.Visit, Game.HomeOffer.Use);
            Assert.IsTrue(Game.TryShop(Ape));
            Assert.IsFalse(Page.IsOpen);
            Assert.AreEqual(before, System.IO.File.ReadAllText(Game.Cosmetics.Store.FilePath));
            Home.ShowOwn();
            Assert.IsTrue(!Built(Rack).activeSelf && Built(Ramp).activeSelf && Look(Corner, 0).activeSelf && !Home.Hooks[1].IsFull);
        }

        /// <summary>Waits below, rides up and steps over the railing onto the deck.</summary>
        [UnityTest]
        public IEnumerator TheLiftBringsItUpToTheDeck()
        {
            Build(Lift);
            HomeLift lift = Home.GetComponentInChildren<HomeLift>();
            yield return Until(() => lift.Share <= 0f, lift.Period + 1f);
            yield return stage.StandAt(lift.transform.position + Vector3.up * 0.1f, Home.transform.eulerAngles.y - 30f);
            yield return Until(() => lift.Share <= 0f, lift.Period + 1f);
            yield return Until(() => lift.Share >= 1f, lift.Period + 1f);
            Assert.Greater(Local.y, 0.9f, "It fell off on the way");
            StyleCapture.Shot("home_lift_top");
            Vector3 way = lift.transform.forward;
            Ape.ExternalMove = way;
            yield return StyleCapture.Wait(0.35f);
            Ape.PressTraverse();
            yield return StyleCapture.Wait(0.9f);
            Ape.ExternalMove = Vector3.zero;
            yield return Until(() => Ape.State == ApeState.Ground && Ape.GroundedTime > 0.3f, 3f);
            Assert.AreEqual(0f, Local.y, 0.3f, "It is not on the deck: " + Local);
        }

        [UnityTest]
        public IEnumerator WhoStandsUnderTheLiftIsNotPressedIntoTheGround()
        {
            Build(Lift);
            HomeLift lift = Home.GetComponentInChildren<HomeLift>();
            Vector3 below = lift.transform.parent.position + Vector3.up * 0.1f;
            yield return Until(() => lift.Share >= 1f, lift.Period + 1f);
            yield return stage.StandAt(below, 0f);
            float ground = Ape.transform.position.y;
            yield return Until(() => lift.Share <= 0f, lift.Period + 1f);
            yield return StyleCapture.Wait(0.5f);
            Assert.AreEqual(ground, Ape.transform.position.y, 0.35f);
        }

        [UnityTest]
        public IEnumerator TheCartJumpsOverTheRampAndLandsOnItsWheels()
        {
            Build(Ramp);
            Time.captureFramerate = 50;
            GolfCart cart = Game.Cart;
            Vector3 start = Home.transform.TransformPoint(new Vector3(1f, -4.05f, -9.9f));
            Quaternion way = Home.transform.rotation * Quaternion.Euler(0f, -90f, 0f);
            cart.Body.position = cart.transform.position = start;
            cart.Body.rotation = cart.transform.rotation = way;
            cart.Body.linearVelocity = cart.Body.angularVelocity = Vector3.zero;
            yield return StyleCapture.Wait(0.3f);
            Ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => Ape.State == ApeState.Cart, 3f);
            float high = -99f, least = 1f, down = 0f;
            for (float end = Time.time + 6f; Time.time < end && Home.transform.InverseTransformPoint(cart.transform.position).x > -21f;)
            {
                cart.Drive(1f, 0f, false);
                yield return new WaitForFixedUpdate();
                high = Mathf.Max(high, Home.transform.InverseTransformPoint(cart.transform.position).y);
                least = Mathf.Min(least, cart.transform.up.y);
            }
            StyleCapture.Shot("home_ramp_jump");
            for (float end = Time.time + 5f; Time.time < end && down < 0.5f;)
            {
                cart.Drive(0f, 0f, cart.WheelsDown > 2);
                yield return new WaitForFixedUpdate();
                down = cart.WheelsDown > 2 ? down + Time.fixedDeltaTime : 0f;
                least = Mathf.Min(least, cart.transform.up.y);
            }
            Vector3 at = Home.transform.InverseTransformPoint(cart.transform.position);
            Debug.Log("[Home] ramp: highest " + high.ToString("0.00") + ", least upright " + least.ToString("0.00") + ", ended at " + at + " with " + cart.Speed.ToString("0.0") + " m/s");
            StyleCapture.Shot("home_ramp_landing");
            Assert.Greater(down, 0.4f, "It did not come down on its wheels");
            Assert.Less(at.x, -17f, "It got stuck");
            Assert.Greater(high, -2.9f, "It did not go over the ramp");
            Assert.Greater(least, 0.6f, "It fell over");
        }

        [UnityTest]
        public IEnumerator ThePaperLanternsGlowInTheEveningWithoutALightOfTheirOwn()
        {
            Home.Choose(Home.Catalog.Spots[Yard], Home.Catalog.Spots[Yard].Variants[1]);
            Material paper = Look(Yard, 1).GetComponentInChildren<Renderer>().sharedMaterials.Single(m => m.name == "TreehousePaper");
            Assert.IsTrue(paper.IsKeywordEnabled("_EMISSION"), "Its glow is not drawn at all");
            Game.Day.Hold(14f);
            yield return StyleCapture.Wait(0.2f);
            Assert.Less(paper.GetColor("_EmissionColor").maxColorComponent, 0.1f, "They are on by day");
            Game.Day.Hold(20f);
            yield return StyleCapture.Wait(0.2f);
            Assert.Greater(paper.GetColor("_EmissionColor").maxColorComponent, 0.5f, "They stay dark");
            Assert.IsEmpty(Home.GetComponentsInChildren<Light>(true));
        }

        [UnityTest]
        public IEnumerator Pictures()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            Give(400);
            yield return StandAt(Home.transform.Find("Board"), 0f);
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("home_prompt");
            Page.Open(Game);
            Rect all = new Rect(0f, 0f, 1920f, 1080f);
            for (int tab = 0; tab < 3; tab++)
            {
                for (int tile = 0; tile < 3; tile++)
                {
                    yield return CosmeticStage.Settle(0.6f);
                    StyleCapture.Shot("home_page_" + tab + "_" + tile);
                    CollectionAssert.IsEmpty(UiScreen.Problems(Root, Root.worldBound));
                    UiPress.Move(Root, tile == 1 ? NavigationMoveEvent.Direction.Down : NavigationMoveEvent.Direction.Right);
                }
                UiPress.Move(Root, NavigationMoveEvent.Direction.Next);
            }
            foreach ((int width, int height, int text) in new[] { (1280, 800, 100), (2560, 1080, 100), (1920, 1080, 150), (1280, 800, 150) })
            {
                Game.Options.TextSize = text;
                PanelShot.Stay(width, height);
                yield return CosmeticStage.Settle(0.6f);
                StyleCapture.Shot("home_page_" + width + "x" + height + "_" + text, width, height);
                CollectionAssert.IsEmpty(UiScreen.Problems(Root, Root.worldBound), width + "x" + height + " " + text);
            }
            PanelShot.Release();
            Game.Options.Reset();
            for (int i = 0; i < 3; i++)
            {
                Home.Buy(Home.Catalog.Upgrades[i]);
            }
            Page.Close();
            Vector3 At(float x, float y, float z) => Home.transform.TransformPoint(new Vector3(x, y, z));
            StyleCapture.Frame(At(-12f, -1f, -17f), At(-2f, -2.8f, -6.5f), 55f);
            yield return null;
            StyleCapture.Shot("home_yard", false);
            StyleCapture.Frame(At(-0.5f, -1.8f, -14f), At(2.6f, -3f, -7.6f), 55f);
            yield return null;
            StyleCapture.Shot("home_yard_east", false);
            Game.Day.Hold(20f);
            Home.Choose(Home.Catalog.Spots[Yard], Home.Catalog.Spots[Yard].Variants[1]);
            Home.Choose(Home.Catalog.Spots[Corner], Home.Catalog.Spots[Corner].Variants[2]);
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("home_yard_evening", false);
            StyleCapture.Frame(At(-7f, -2.6f, -13.5f), At(-2f, -1.6f, -6.9f), 55f);
            yield return null;
            StyleCapture.Shot("home_lanterns_evening", false);
        }

        // ------------------------------------------------------------------ helpers
        private Vector3 Local => Home.transform.InverseTransformPoint(Ape.transform.position);

        private string Focused => UiPress.Focused(Root)?.name;

        private GameObject Built(int upgrade) => Home.Upgrades[upgrade].Built;

        private GameObject Look(int spot, int variant) => Home.Spots[spot].Looks[variant];

        private PropItem Prop(HomeHook hook) => Game.Level.Props.First(p => p.Definition == hook.Gear.Prop);

        private void Move(NavigationMoveEvent.Direction direction, string to)
        {
            UiPress.Move(Root, direction);
            Assert.AreEqual(to, Focused, direction.ToString());
        }

        private void Give(int coins) => Assert.IsTrue(Game.Wallet.Add(coins));

        /// <summary>Without walking to the board, and with the coins there were before.</summary>
        private void Build(int upgrade)
        {
            Give(Home.Catalog.Upgrades[upgrade].Price);
            Assert.AreEqual(HomeResult.Done, Home.Buy(Home.Catalog.Upgrades[upgrade]));
        }

        private IEnumerator Load()
        {
            Random.InitState(7);
            Time.captureFramerate = 60;
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            yield return stage.Use(SandboxGame.Instance);
            Game.Options.StopSaving();
            Game.Options.Reset();
            Ape.ExternalInput = true;
            yield return StyleCapture.Wait(0.3f);
        }

        private IEnumerator OpenPage()
        {
            yield return StandAt(Home.transform.Find("Board"), 0f);
            StringAssert.StartsWith("Plan your home", Prompt);
            Ape.PressInteract();
            Assert.IsTrue(Page.IsOpen);
            yield return CosmeticStage.Settle(0.1f);
        }

        /// <summary>In front of a piece, that far to its right.</summary>
        private IEnumerator StandAt(Transform piece, float right)
        {
            Transform area = piece.GetComponentInChildren<StandingArea>().transform;
            yield return stage.StandAt(area.TransformPoint(new Vector3(right, 0.1f, -0.5f)), area.eulerAngles.y);
            yield return StyleCapture.Wait(0.3f);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float end = Time.time + seconds; !done() && Time.time < end;)
            {
                yield return null;
            }
            Assert.IsTrue(done(), "Waited too long");
        }
    }
}
