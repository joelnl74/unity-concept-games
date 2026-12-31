using System.Collections;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>Going into the five shops, and what changes hands at their counters.</summary>
    public class ShopTests
    {
        /// <summary>From the street through the door to the counter, metres in the world.</summary>
        private static readonly (string shop, Vector2[] way)[] Ways =
        {
            ("Cafe", new[] { new Vector2(-33.78f, 7.2f), new Vector2(-33.78f, 11.4f), new Vector2(-36.1f, 12.7f) }),
            ("Books", new[] { new Vector2(-18.65f, 8f), new Vector2(-18.65f, 11.5f), new Vector2(-17f, 12.4f) }),
            ("Outfitter", new[] { new Vector2(1.7f, 7.4f), new Vector2(1.7f, 11f), new Vector2(0.2f, 12.3f) }),
            ("Bakery", new[] { new Vector2(20.85f, 8f), new Vector2(20.85f, 12f), new Vector2(16f, 12.5f) }),
            ("Boathouse", new[] { new Vector2(36.9f, 7.4f), new Vector2(36.9f, 11f), new Vector2(36.1f, 12.2f) }),
        };

        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;
        private SandboxGame Game => stage.Game;
        private ShopScreen Screen => Game.Menus.Shop;
        private int Coins => stage.Cosmetics.Store.Current.coins;
        private Button Confirm => stage.Part<Button>("shopConfirm");

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
            Ape.ExternalInput = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            stage.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryShopCanBeWalkedIntoAndOutOfAgain([Values(0, 1, 2, 3, 4)] int which)
        {
            (string name, Vector2[] way) = Ways[which];
            ShopCounter counter = Counter(name);
            ShopDoor door = counter.transform.parent.GetComponentInChildren<ShopDoor>();
            yield return stage.StandAt(new Vector3(way[0].x, 0.25f, way[0].y - 1.5f), 0f);
            yield return StyleCapture.Wait(0.6f);
            Assert.IsNull(Game.CounterInReach);
            Assert.Less(door.Open, 0.01f, "The door is open before anybody comes");
            StyleCapture.Shot("shop_" + name + "_street");
            float widest = 0f;
            foreach (Vector2 next in way)
            {
                yield return WalkTo(next, () => widest = Mathf.Max(widest, door.Open));
            }
            Assert.Greater(widest, 0.99f, "The door did not open");
            Assert.AreEqual(ApeState.Ground, Ape.State);
            Vector3 edge = door.transform.TransformPoint(new Vector3(name == "Cafe" ? -1.2f : 1.2f, 1f, 0f));
            Assert.Greater(edge.z, door.transform.position.z - 0.35f, "The open door stands in the way of people on the pavement");
            yield return StyleCapture.Wait(1f);
            Assert.AreSame(counter, Game.CounterInReach);
            StringAssert.Contains("Shop", Game.Hud.GetComponentInChildren<UIDocument>().rootVisualElement.Query<Label>().ToList().First(l => l.name == "promptText").text);
            StyleCapture.Shot("shop_" + name + "_counter");
            Assert.Less(door.Open, 0.01f, "The door stays open");
            // the door is set back between the shop windows, so the display beside it, still in the room, is a little nearer to the street
            Assert.Greater(Game.Cam.transform.position.z, door.transform.position.z - 0.5f, "The camera was left outside");
            Vector3 stand = counter.transform.position;
            StyleCapture.Frame(stand + new Vector3(3.6f, 2.0f, -1.6f), stand + new Vector3(-0.4f, 0.75f, 0.9f), 62f);
            yield return null;
            StyleCapture.Shot("shop_" + name + "_room", false);
            StyleCapture.Release();
            Game.Day.Hold(20f);
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("shop_" + name + "_evening");
            Game.Day.Hold(Game.Day.Config.StartHour);
            foreach (Vector2 back in way.Reverse())
            {
                yield return WalkTo(back, null);
            }
            Assert.IsNull(Game.CounterInReach);
        }

        [UnityTest]
        public IEnumerator AnOutfitIsBoughtWornSavedAndSoldAgain()
        {
            Give(40);
            yield return StandAt("Outfitter");
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Assert.AreEqual(MenuScreen.Shop, Game.Menus.Screen);
            Assert.IsTrue(ConceptRuntime.Paused, "Alone the clock stands still");
            Assert.IsFalse(Screen.IsSelling);
            CosmeticDefinition beanie = stage.Item("head.knit_beanie");
            Assert.AreEqual("Buy for 30", Confirm.text);
            StyleCapture.Shot("shop_menu_buy");
            Press(Confirm);
            Assert.IsTrue(stage.Cosmetics.Owns(beanie), Screen.Status);
            Assert.AreEqual(10, Coins);
            var purse = stage.Part<CoinPurse>("shopCoins");
            Assert.AreEqual("40 -30", purse.Number + " " + purse.Change);
            StringAssert.Contains(beanie.Id, File.ReadAllText(stage.Cosmetics.Store.FilePath));
            if (stage.Cosmetics.Worn(CosmeticSlot.Head) != beanie)
            {
                Press(Confirm);
            }
            Assert.AreSame(beanie, stage.Cosmetics.Worn(CosmeticSlot.Head));
            yield return CosmeticStage.Settle();
            StyleCapture.Shot("shop_menu_bought");
            Game.Menus.Resume();

            yield return stage.Load();
            Ape.ExternalInput = true;
            Assert.AreEqual(10, Coins, "The coins were not in the save");
            Assert.AreSame(stage.Item("head.knit_beanie"), stage.Cosmetics.Worn(CosmeticSlot.Head));

            yield return StandAt("Outfitter");
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Screen.Turn();
            yield return CosmeticStage.Settle();
            Assert.AreEqual("Sell for 15", Confirm.text);
            StyleCapture.Shot("shop_menu_sell");
            Press(Confirm);
            Assert.AreEqual(25, Coins);
            Assert.IsFalse(stage.Cosmetics.Owns(stage.Item("head.knit_beanie")));
            Assert.IsNull(stage.Cosmetics.Worn(CosmeticSlot.Head), "Sold, and still on its head");
            StringAssert.Contains("15 coins", Screen.Status);
        }

        [UnityTest]
        public IEnumerator WhatCostsTooMuchIsOnlyTriedOn()
        {
            Give(12);
            yield return StandAt("Outfitter");
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            for (int i = 0; i < 2; i++)
            {
                UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Down);
            }
            CosmeticTile crown = stage.Menus.Query<CosmeticTile>().ToList().First(t => t.name == "good4");
            Assert.AreSame(crown, UiPress.Focused(stage.Menus));
            Assert.IsFalse(Confirm.enabledSelf);
            Assert.AreEqual("You need 288 more coins.", Screen.Status);
            yield return CosmeticStage.Settle();
            Assert.IsTrue(stage.Wearer.GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("GoldCrown") && r.enabled), "It is not tried on");
            StyleCapture.Shot("shop_menu_crown");
            UiPress.Submit(crown);
            Assert.AreEqual(12, Coins);
            UiPress.Cancel(stage.Menus);
            yield return CosmeticStage.Settle();
            Assert.IsFalse(Game.Menus.IsOpen);
            Assert.IsFalse(stage.Wearer.GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("GoldCrown") && r.enabled), "It kept what it did not pay for");
        }

        [UnityTest]
        public IEnumerator AThingIsBoughtIntoTheHandAndSoldForLess()
        {
            Give(20);
            yield return StandAt("Books");
            ShopCounter counter = Game.CounterInReach;
            PropDefinition book = counter.Shop.Goods[0].Prop;
            PropItem first = counter.StockOf(book).Prop;
            Assert.IsTrue(first.IsForSale);
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Assert.AreEqual("Buy for 20", Confirm.text);
            Press(Confirm);
            Assert.AreSame(first, Ape.Carried);
            Assert.AreEqual(0, Coins);
            Assert.IsNotNull(counter.StockOf(book), "There were two");
            Assert.AreNotSame(first, counter.StockOf(book).Prop);
            Game.Menus.Resume();
            yield return StyleCapture.Wait(0.5f);
            StyleCapture.Shot("shop_book_in_hand");
            Assert.AreSame(counter, Game.CounterInReach);
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Assert.IsTrue(Screen.IsSelling, "It did not see what the orangutan carries");
            Assert.AreEqual("Sell for 8", Confirm.text);
            Press(Confirm);
            Assert.IsNull(Ape.Carried);
            Assert.AreEqual(8, Coins);
            Game.Menus.Resume();
            yield return StyleCapture.Wait(1.5f);
            Assert.IsTrue(first.IsForSale, "It is not back on the counter");
            Assert.Less(Vector3.Distance(first.transform.position, first.Home), 0.05f);
        }

        [UnityTest]
        public IEnumerator GoodsCannotBeTakenWithoutPaying()
        {
            yield return StandAt("Boathouse");
            PropItem bucket = Game.CounterInReach.StockOf(Game.CounterInReach.Shop.Goods[0].Prop).Prop;
            yield return stage.StandAt(bucket.transform.position + new Vector3(0f, 0.1f, -0.75f), 0f);
            Ape.PressInteract();
            yield return StyleCapture.Wait(0.4f);
            Assert.IsNull(Ape.Carried);
            Assert.IsTrue(bucket.IsForSale);
        }

        /// <summary>In at the east door, round the offers to the checkout, and out with a paid orange.</summary>
        [UnityTest]
        public IEnumerator TheMarketSellsGroceriesAtItsCheckout()
        {
            ShopCounter counter = Counter("Market");
            Vector2 front = new Vector2(64f, 9f);
            Vector2[] way = { new Vector2(9.9f, 1.8f), new Vector2(8.35f, 3f), new Vector2(8.2f, 6.2f), new Vector2(9.9f, 7.4f), new Vector2(10.1f, 9.1f) };
            yield return stage.StandAt(new Vector3(front.x + 9.9f, 0.3f, front.y - 2f), 0f);
            foreach (Vector2 next in way)
            {
                yield return WalkTo(front + next, null);
            }
            Ape.ExternalMove = Vector3.zero;
            yield return StyleCapture.Wait(1f);
            Assert.AreSame(counter, Game.CounterInReach);
            StyleCapture.Shot("shop_Market_counter");
            Vector3 stand = counter.transform.position;
            StyleCapture.Frame(stand + new Vector3(-2.4f, 1.9f, -2f), stand + new Vector3(0.2f, 0.9f, 0.9f), 58f);
            yield return StyleCapture.Wait(0.3f);
            StyleCapture.Shot("shop_Market_room");
            Game.Day.Hold(20f);
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("shop_Market_evening");
            Game.Day.Hold(Game.Day.Config.StartHour);
            StyleCapture.Release();

            Give(5);
            PropItem orange = counter.StockOf(counter.Shop.Goods[2].Prop).Prop;
            Assert.AreEqual("Orange", orange.Type);
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Right);
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Right);
            yield return CosmeticStage.Settle();
            StyleCapture.Shot("shop_Market_menu");
            Assert.AreEqual("Buy for 3", Confirm.text);
            Press(Confirm);
            Assert.AreSame(orange, Ape.Carried);
            Assert.AreEqual(2, Coins);
            Game.Menus.Resume();
            yield return StyleCapture.Wait(0.5f);
            for (int i = way.Length - 2; i >= 0; i--)
            {
                yield return WalkTo(front + way[i], null);
            }
            yield return WalkTo(front + new Vector2(9.9f, -2f), null);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreSame(orange, Ape.Carried, "It lost what it paid for");
            Assert.Less(Ape.transform.position.z, front.y);
        }

        [UnityTest]
        public IEnumerator ACanOfBeerIsBoughtAndDrunk()
        {
            ShopCounter counter = Counter("Market");
            int place = counter.Shop.Goods.ToList().FindIndex(g => g.Prop != null && g.Prop.TypeName == "Can of beer");
            Assert.GreaterOrEqual(place, 0);
            PropItem can = counter.StockOf(counter.Shop.Goods[place].Prop).Prop;
            yield return StandAt("Market");
            Give(5);
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            for (int i = 0; i < place; i++)
            {
                UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Right);
            }
            yield return CosmeticStage.Settle();
            StyleCapture.Shot("shop_Market_beer");
            Assert.AreEqual("Buy for 5", Confirm.text);
            Press(Confirm);
            Assert.AreSame(can, Ape.Carried);
            Assert.AreEqual(0, Coins);
            Game.Menus.Resume();
            yield return stage.StandAt(new Vector3(74f, 0.3f, 7f), 180f);
            Assert.AreEqual(Interaction.Drink, Ape.Interaction);
            Ape.PressInteract();
            yield return StyleCapture.Wait(can.Drink.Config.Seconds + 0.5f);
            Assert.IsTrue(can.Drink.IsEmpty);
            Assert.AreEqual(0, Coins, "Drinking brings nothing");
        }

        [UnityTest]
        public IEnumerator TheMarketBuysFruitButNotItsOwnCratesAndTrolleys()
        {
            ShopDefinition market = Counter("Market").Shop;
            PropItem[] loose = Game.Level.Props.Where(p => p.Type == "Shopping trolley" || p.Type == "Fruit crate").ToArray();
            Assert.IsNotEmpty(loose);
            Assert.IsTrue(loose.All(p => market.WishFor(p) == null));
            PropItem banana = Game.Level.Props.First(p => p.Type == "Banana" && !p.IsShopStock);
            yield return StandAt("Market");
            Ape.Receive(banana);
            yield return null;
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Assert.IsTrue(Screen.IsSelling);
            Assert.AreEqual("Sell for 1", Confirm.text);
            Press(Confirm);
            Assert.AreEqual(1, Coins);
            Assert.IsNull(Ape.Carried);
            Game.Menus.Resume();
        }

        [UnityTest]
        public IEnumerator SomethingFromTheStreetIsSoldAndComesBackThere()
        {
            PropItem banana = Game.Level.Props.First(p => p.Type == "Banana" && !p.IsShopStock);
            yield return StandAt("Bakery");
            Ape.Receive(banana);
            Assert.AreSame(banana, Ape.Carried);
            yield return null;
            Ape.PressInteract();
            yield return CosmeticStage.Settle();
            Assert.IsTrue(Screen.IsSelling);
            StyleCapture.Shot("shop_menu_banana");
            Press(Confirm);
            Assert.AreEqual(2, Coins);
            Assert.IsNull(Ape.Carried);
            Game.Menus.Resume();
            yield return StyleCapture.Wait(0.06f);
            Assert.Less(Vector3.Distance(banana.transform.position, banana.Home), 0.05f);
            yield return StyleCapture.Wait(3f);
            Debug.Log("[Shop] the banana was put at " + banana.Home + " and lies at " + banana.transform.position);
            Assert.Less(Vector3.Distance(banana.transform.position, banana.Home), 1.2f, "It did not stay near its stall");
        }

        /// <summary>Nobody but an orangutan opens a door, so a person must keep to the street side of a shut one, and not stop there.</summary>
        [UnityTest]
        public IEnumerator PeopleOnThePavementKeepOutOfTheDoorways()
        {
            Townsperson[] people = Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Exclude);
            ShopDoor[] doors = Object.FindObjectsByType<ShopDoor>(FindObjectsInactive.Exclude);
            Assert.AreEqual(5, doors.Length);
            foreach (ShopDoor door in doors)
            {
                Vector3 middle = door.GetComponent<Renderer>().bounds.center;
                yield return stage.StandAt(new Vector3(middle.x, 0.25f, middle.z - 1.2f), 180f);
                float end = Time.time + 12f;
                while (Time.time < end)
                {
                    foreach (Townsperson person in people)
                    {
                        Vector3 off = person.transform.position - middle;
                        Assert.IsFalse(Mathf.Abs(off.x) < 0.7f && off.z > -0.1f && off.z < 1.2f, person.name + " went through " + door.name);
                    }
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator Cost()
        {
            foreach ((string name, Vector2[] way) in Ways)
            {
                yield return stage.StandAt(new Vector3(way[2].x, 0.3f, way[2].y), 0f);
                foreach (float hour in new[] { 15f, 20f })
                {
                    Game.Day.Hold(hour);
                    Vector3 stand = Counter(name).transform.position;
                    StyleCapture.Frame(stand + new Vector3(3f, 1.9f, -1f), stand + new Vector3(-0.4f, 0.75f, 0.9f), 62f);
                    yield return StyleCapture.Wait(0.3f);
                    StyleCapture.Cost("inside " + name + " " + hour, 200);
                    StyleCapture.Frame(new Vector3(way[0].x - 3f, 2f, 3f), new Vector3(way[0].x, 1.4f, 10f), 62f);
                    yield return StyleCapture.Wait(0.3f);
                    Transform house = Counter(name).transform.parent;
                    Renderer[] inside = house.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r.name.EndsWith("_Inside") || r.GetComponentInParent<Shopkeeper>() != null)).ToArray();
                    for (int round = 0; round < 3; round++)
                    {
                        StyleCapture.Cost("front " + name + " " + hour, 200);
                        System.Array.ForEach(inside, r => r.enabled = false);
                        StyleCapture.Cost("front empty " + name + " " + hour, 200);
                        System.Array.ForEach(inside, r => r.enabled = true);
                    }
                }
                StyleCapture.Release();
            }
        }

        [Test]
        public void NobodyGetsRichByBuyingAndSelling()
        {
            ShopDefinition[] shops = ShopCounter.Placed.Select(c => c.Shop).ToArray();
            Assert.AreEqual(6, shops.Length);
            foreach (ShopGood good in shops.SelectMany(s => s.Goods).Where(g => g.Prop != null))
            {
                foreach (ShopWish wish in shops.SelectMany(s => s.Wishes).Where(w => w.Prop == good.Prop))
                {
                    Assert.Less(wish.Pays, good.Price, good.Title);
                }
            }
            foreach (ShopCounter counter in ShopCounter.Placed)
            {
                foreach (ShopGood good in counter.Shop.Goods.Where(g => g.Prop != null))
                {
                    Assert.IsNotNull(counter.StockOf(good.Prop), counter.Shop.name + " has no " + good.Title);
                }
            }
        }

        [Test]
        public void WhatIsHiddenInTownIsNeverForSale()
        {
            CosmeticDefinition[] hidden = Object.FindObjectsByType<CosmeticPickup>(FindObjectsInactive.Include).Select(p => p.Item)
                .Concat(Object.FindObjectsByType<CosmeticObjective>(FindObjectsInactive.Include).Select(o => o.Item)).ToArray();
            Assert.Greater(hidden.Length, 5);
            foreach (ShopCounter counter in ShopCounter.Placed)
            {
                CollectionAssert.IsEmpty(counter.Shop.Goods.Where(g => g.Outfit != null && hidden.Contains(g.Outfit)).Select(g => g.Title));
            }
        }

        [UnityTest]
        public IEnumerator CoinsThatCouldNotBePaidBackAreTriedAgain()
        {
            Give(5);
            using (CosmeticStage.BlockSaving())
            {
                Game.Wallet.Refund(20);
                Assert.AreEqual(5, Coins);
            }
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(25, Coins);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(25, Coins, "They came twice");
        }

        private static ShopCounter Counter(string shop) => ShopCounter.Placed.First(c => c.Shop.name == shop);

        private void Give(int coins)
        {
            Assert.IsTrue(Game.Wallet.Add(coins));
            Assert.AreEqual(coins, Coins);
        }

        private IEnumerator StandAt(string shop)
        {
            ShopCounter counter = Counter(shop);
            yield return stage.StandAt(counter.transform.position + Vector3.up * 0.1f, 0f);
            Assert.AreSame(counter, Game.CounterInReach);
        }

        private static void Press(Button button)
        {
            Assert.IsTrue(button.enabledInHierarchy, button.text);
            UiPress.Submit(button);
        }

        private IEnumerator WalkTo(Vector2 place, System.Action look)
        {
            float end = Time.time + 9f;
            while (true)
            {
                Vector3 to = new Vector3(place.x, 0f, place.y) - Ape.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.35f)
                {
                    break;
                }
                Assert.Less(Time.time, end, "Stuck at " + Ape.transform.position + " on the way to " + place);
                Ape.ExternalMove = to.normalized * Mathf.Clamp(to.magnitude, 0.3f, 0.6f);
                look?.Invoke();
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
        }
    }
}
