using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Move = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the backpack shows, where the focus goes in it, and that it is only ever about the player at this machine.</summary>
    public class BackpackTests
    {
        private CosmeticStage stage;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private BackpackScreen Pack => Game.Menus.Backpack;
        private string Focused => UiPress.Focused(stage.Menus)?.name;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
        }

        [TearDown]
        public void Close()
        {
            PanelShot.Release();
            UiPlayers.Set(Game, false, true);
            stage.Close();
        }

        private void Go(params Move[] ways)
        {
            foreach (Move way in ways)
            {
                UiPress.Move(stage.Menus, way);
            }
        }

        private void OpenAt(BackpackTab tab)
        {
            Game.Menus.ToggleBackpack();
            UiPress.Submit(stage.Part<Button>("pack" + tab));
            Pack.First.Focus();
        }

        /// <summary>Two steps back need two frames between them: Escape arrives twice.</summary>
        private static IEnumerator Apart() => SettingsStage.Frames(2);

        // ------------------------------------------------------------------ opening and closing
        [UnityTest]
        public IEnumerator ItGoesBackToWhereItWasOpened()
        {
            Label back = stage.Part<Label>("backHelp");
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(MenuScreen.Backpack, Game.Menus.Screen);
            Assert.IsTrue(ConceptRuntime.Paused, "Alone the clock stands still");
            Assert.AreEqual("Close", back.text);
            UiPress.Cancel(stage.Menus);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            Assert.IsFalse(ConceptRuntime.Paused);
            yield return Apart();

            Game.ToggleMenu();
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(MenuScreen.Backpack, Game.Menus.Screen);
            Assert.AreEqual("Back", back.text);
            yield return Apart();
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen, "The key leaves the way it came");
            yield return Apart();
            Assert.IsTrue(ConceptRuntime.Paused);

            UiPress.Submit(stage.Part<Button>("openSettings"));
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen, "The key pulled the settings away");
        }

        [UnityTest]
        public IEnumerator ItOpensWithWhatIsNewAndOtherwiseWhereItWasClosed()
        {
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(BackpackTab.Items, Pack.Tab);
            Game.Menus.TurnPage(-1);
            Assert.AreEqual(BackpackTab.Collection, Pack.Tab, "The pages do not go round");
            Game.Menus.ToggleBackpack();
            yield return Apart();
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(BackpackTab.Collection, Pack.Tab);
            Game.Menus.ToggleBackpack();

            yield return stage.StandAtCrate();
            Ape.PressInteract();
            UiPress.Cancel(stage.Menus);
            Game.Menus.ToggleBackpack();
            Assert.AreEqual(BackpackTab.Clothes, Pack.Tab);
            Assert.AreSame(stage.Cap, Pack.Wardrobe.Chosen.Item);
        }

        // ------------------------------------------------------------------ items
        [UnityTest]
        public IEnumerator EmptyHandsSaySoAndTheFocusHasAPlace()
        {
            PackStage.Rack(Game, 0);
            OpenAt(BackpackTab.Items);
            yield return CosmeticStage.Settle(0.1f);
            Assert.AreEqual(0, Pack.Items.Entries.Count);
            Assert.IsTrue(UiScreen.IsShown(stage.Part<Label>("itemsEmpty")));
            Assert.IsFalse(UiScreen.IsShown(stage.Part<VisualElement>("itemsScroll")), "An empty grid promises something");
            Assert.AreEqual("packBack", Focused);
            Go(Move.Up);
            Assert.AreEqual("packItems", Focused);
            Go(Move.Down);
            Assert.AreEqual("packBack", Focused);
        }

        [UnityTest]
        public IEnumerator TheHandAndTheOwnRackAreShownWithWhatTheyAreGoodFor()
        {
            PackStage.Rack(Game, 2);
            PropItem banana = PackStage.Loose(Game, "prop.banana");
            Assert.IsTrue(Ape.Receive(banana));
            OpenAt(BackpackTab.Items);
            yield return CosmeticStage.Settle(0.1f);
            Assert.AreEqual(3, Pack.Items.Entries.Count);
            CosmeticTile first = stage.Part<CosmeticTile>("item0");
            Assert.AreEqual("Banana", first.Q<Label>(className: "tile__name").text);
            Assert.AreEqual("In your hand", first.Note);
            Assert.AreEqual(banana.Definition.Use, Pack.Items.Text);
            Go(Move.Right);
            Assert.AreEqual("item1", Focused);
            Assert.AreEqual("On your tool rack", stage.Part<CosmeticTile>("item1").Note);
            Assert.AreEqual(Pack.Items.Entries[1].Kind.Use, Pack.Items.Text);
            Go(Move.Down);
            Assert.AreEqual("item2", Focused, "The last row is not full, and cannot be reached from the right");
            Go(Move.Down);
            Assert.AreEqual("packBack", Focused);
            Go(Move.Down);
            Assert.AreEqual("packItems", Focused, "It does not go round");
        }

        [UnityTest]
        public IEnumerator InASharedTownItFollowsWhatHappensMeanwhile()
        {
            UiPlayers.Set(Game, true, true);
            Game.Menus.StopsTime = false;       // what the shared game does
            PackStage.Rack(Game, 0);
            PropItem banana = PackStage.Loose(Game, "prop.banana");
            Assert.IsTrue(Ape.Receive(banana));
            OpenAt(BackpackTab.Items);
            Assert.IsFalse(ConceptRuntime.Paused, "It stops the other player");
            yield return null;
            Assert.AreEqual("item0", Focused);
            Ape.Forget(banana);
            yield return CosmeticStage.Settle(0.1f);
            Assert.AreEqual(0, Pack.Items.Entries.Count);
            Assert.AreEqual("packBack", Focused, "The focus stayed on something that is gone");
        }

        [UnityTest]
        public IEnumerator AGuestSeesTheirOwnThingsAndNotThoseOfTheHost()
        {
            PackStage.Rack(Game, 1);
            HomeSave host = new HomeSave();
            foreach (HomeUpgrade upgrade in Game.Home.Catalog.Upgrades)
            {
                host.Add(upgrade.Id);
            }
            foreach (HomeHook hook in Game.Home.Hooks)
            {
                host.stored.Add(new PlacedItem(hook.Id, hook.Gear.Id));
            }
            Game.Home.ShowHost(host);
            OpenAt(BackpackTab.Items);
            yield return null;
            Assert.AreEqual(1, Pack.Items.Entries.Count);
            UiPress.Submit(stage.Part<Button>("packCollection"));
            Assert.AreEqual("1 of 3", Pack.Collection.Groups.First(g => g.Title == CollectionBook.Home).Count);
            Game.Home.ShowOwn();
        }

        [UnityTest]
        public IEnumerator InTheCartItOpensAndClosesAndTheCartIsStillThere()
        {
            Ape.Teleport(Game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return StyleCapture.Wait(1.5f);
            Assert.AreEqual(ApeState.Cart, Ape.State);
            foreach (BackpackTab tab in new[] { BackpackTab.Items, BackpackTab.Clothes, BackpackTab.Collection })
            {
                OpenAt(tab);
                yield return CosmeticStage.Settle(0.3f);
                Game.Menus.ToggleBackpack();
                yield return CosmeticStage.Settle(0.1f);
                Assert.AreEqual(ApeState.Cart, Ape.State);
                Assert.IsTrue(Game.Cam.enabled, "The camera was not given back");
            }
        }

        // ------------------------------------------------------------------ coins
        [UnityTest]
        public IEnumerator TheCoinsAreOnEveryPageAndFollowQuickChanges()
        {
            Game.Wallet.Add(10);
            OpenAt(BackpackTab.Items);
            CoinPurse purse = stage.Part<CoinPurse>("packCoins");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(UiScreen.IsShown(purse));
                StringAssert.Contains("10", purse.Number);
                Game.Menus.TurnPage(1);
            }
            for (int i = 0; i < 4; i++)
            {
                Game.Wallet.Add(5);
                yield return null;
            }
            yield return CosmeticStage.Settle(1.5f);
            Assert.AreEqual(30, Game.Wallet.Coins);
            StringAssert.Contains("30", purse.Number);
        }

        // ------------------------------------------------------------------ collection
        [UnityTest]
        public IEnumerator TheCollectionCountsWhatThereIsAndHidesWhatIsSecret()
        {
            PackStage.Rack(Game, 1);
            stage.Give();
            FindDefinition lost = Game.LostAndFound.Things[2].Find;
            Game.Cosmetics.Store.Commit(profile => profile.AddFound(lost.Id));
            OpenAt(BackpackTab.Collection);
            yield return null;
            CollectionGroup hidden = Pack.Collection.Groups[0];
            int places = CosmeticPickup.Placed.Select(p => p.Item).Distinct().Count();
            Assert.AreEqual(CollectionBook.Hidden, hidden.Title);
            Assert.AreEqual("1 of " + places, hidden.Count);
            foreach (CollectionThing thing in hidden.Things.Where(t => !t.IsFound))
            {
                Assert.AreEqual("?", thing.Title);
                Assert.AreEqual("Still hidden somewhere in town.", thing.Text);
            }
            CollectionGroup clothes = Pack.Collection.Groups[1];
            Assert.AreEqual(stage.Cosmetics.Catalog.Items.Count, clothes.Things.Count);
            Assert.AreEqual(stage.Cosmetics.Catalog.Items.Count(i => stage.Cosmetics.Owns(i)), clothes.Found);
            Assert.AreEqual(places - 1, clothes.Things.Count(t => t.Title == "?"), "The other page gives away what is hidden");
            Assert.AreEqual("1 of 3", Pack.Collection.Groups[2].Count);
            CollectionGroup lostThings = Pack.Collection.Groups[3];
            Assert.AreEqual(CollectionBook.Lost, lostThings.Title);
            Assert.AreEqual("1 of 16", lostThings.Count);
            Assert.AreEqual(lost.DisplayName, lostThings.Things[2].Title);
            Assert.AreEqual(lost.Description, lostThings.Things[2].Text);
            Assert.AreEqual(15, lostThings.Things.Count(t => t.Title == "?" && t.Text == "Still hidden somewhere in town."));
            Assert.AreEqual(6, Pack.Collection.Groups.Count);
        }

        [UnityTest]
        public IEnumerator TheGroupsAreReachedWithTheFourWaysAlone()
        {
            OpenAt(BackpackTab.Collection);
            yield return CosmeticStage.Settle(0.2f);
            Go(Move.Up);
            Assert.AreEqual("collectionTab0", Focused);
            Go(Move.Left);
            Assert.AreEqual("collectionTab5", Focused, "The photos, and there are none");
            Go(Move.Left);
            Assert.AreEqual("collectionTab4", Focused);
            Assert.AreEqual(CollectionBook.Stunts, Pack.Collection.Group.Title);
            Go(Move.Down);
            Assert.AreEqual("thing0", Focused);
            Go(Move.Up, Move.Up);
            Assert.AreEqual("packCollection", Focused);
            Go(Move.Right);
            Assert.AreEqual("packItems", Focused);
        }

        // ------------------------------------------------------------------ cost and size
        [UnityTest, Timeout(240000)]
        public IEnumerator AnOpenBackpackMakesNoGarbage()
        {
            PackStage.Rack(Game, 3);
            Assert.IsTrue(Ape.Receive(PackStage.Loose(Game, "prop.banana")));
            using GarbageWatch watch = new GarbageWatch();
            foreach (BackpackTab tab in new[] { BackpackTab.Items, BackpackTab.Clothes, BackpackTab.Collection })
            {
                OpenAt(tab);
                yield return CosmeticStage.Settle(1.5f);
                yield return watch.Run(120);
                Game.Menus.ToggleBackpack();
                yield return Apart();
            }
            Debug.Log("[Garbage] backpack: " + watch.Describe());
            Assert.Greater(watch.Seen, 0, "This measures nothing");
            CollectionAssert.IsEmpty(watch.Habits, watch.Describe());
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TwoWholeRowsAreSeenWhateverTheSizeOfTheText()
        {
            stage.GiveAll();
            PackStage.Rack(Game, 1);
            string cut = "";
            foreach (int text in new[] { 100, 110, 120, 130, 140, 150 })
            {
                Game.Options.TextSize = text;
                OpenAt(BackpackTab.Collection);
                for (int group = 0; group < Pack.Collection.Groups.Count; group++)
                {
                    UiPress.Submit(stage.Part<Button>("collectionTab" + group));
                    yield return CosmeticStage.Settle(0.2f);
                    Rect view = stage.Part<ScrollView>("collectionScroll").contentViewport.worldBound;
                    for (int i = 0; i < Mathf.Min(4, Pack.Collection.Group.Things.Count); i++)
                    {
                        Rect tile = stage.Part<CosmeticTile>("thing" + i).worldBound;
                        cut += tile.yMax > view.yMax + 1.5f ? "\n" + Pack.Collection.Group.Title + " " + i + " at " + text + " %: " + tile + " in " + view : "";
                    }
                }
                Game.Menus.ToggleBackpack();
                yield return Apart();
            }
            Assert.IsEmpty(cut, "Cut off" + cut);
        }

        // ------------------------------------------------------------------ toasts
        [UnityTest]
        public IEnumerator ToastsWaitBehindTheCardsInTheMiddle()
        {
            VisualElement hud = Game.Hud.GetComponent<UIDocument>().rootVisualElement;
            bool IsSeen() => hud.Query<Label>(className: "toast__text").ToList().Any(l => l.text == "Listen" && UiScreen.IsShown(l));
            Game.Toast("Listen", ToastKind.Info, 1f);
            Game.ToggleMenu();
            yield return CosmeticStage.Settle(1.8f);
            Assert.IsFalse(IsSeen());
            Game.Menus.Resume();
            yield return CosmeticStage.Settle(0.3f);
            Assert.IsTrue(IsSeen(), "It was missed behind the menu");
            yield return CosmeticStage.Settle(1.8f);
            Assert.IsFalse(IsSeen());
        }
    }
}
