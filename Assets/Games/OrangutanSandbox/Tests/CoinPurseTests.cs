using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>What came or went is read beside the coins and nowhere else, and the corners of the HUD make room for a card.</summary>
    public class CoinPurseTests
    {
        private readonly CosmeticStage stage = new();
        private SandboxGame game;
        private VisualElement hud;

        private CoinPurse Purse => hud.Q<CoinPurse>("purse");

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return stage.Open();
            game = stage.Game;
            hud = game.Hud.GetComponent<UIDocument>().rootVisualElement;
            yield return CosmeticStage.Settle(0.2f);
        }

        [TearDown]
        public void Close()
        {
            PanelShot.Release();
            stage.Close();
        }

        [UnityTest]
        public IEnumerator CoinsInARowAddUpAndThenJoinTheNumber()
        {
            Assert.AreEqual("0", Purse.Number);
            Assert.AreEqual("", Purse.Change);
            float middle = 0f;
            for (int i = 1; i <= 4; i++)
            {
                game.Wallet.Add(i == 1 ? 1 : 2);
                yield return CosmeticStage.Settle(0.4f);
                Assert.AreEqual("0", Purse.Number, "The number changes under the sign");
                Assert.AreEqual("+" + (2 * i - 1), Purse.Change);
                Assert.IsTrue(UiScreen.IsShown(Purse.Q(className: "purse__change")), "The sign cannot be seen");
                if (i == 1)
                {
                    middle = Purse.worldBound.center.x;
                }
            }
            Assert.AreEqual(middle, Purse.worldBound.center.x, 0.6f, "The coins move aside for the sign");
            StyleCapture.Shot("gain_many");
            yield return SettingsStage.Until(() => Purse.Change == "", 2f);
            Assert.AreEqual("7", Purse.Number);
            yield return CosmeticStage.Settle(0.3f);
            Assert.IsFalse(UiScreen.IsShown(Purse.Q(className: "purse__change")), "The sign stays");
            Assert.IsTrue(game.Wallet.Pay(3));
            Assert.AreEqual("7 -3", Purse.Number + " " + Purse.Change);
        }

        [UnityTest]
        public IEnumerator WhatIsSpentAtACounterStandsBesideTheCoinsThere()
        {
            game.Wallet.Add(45);
            game.Menus.ShowShop(ShopCounter.Placed.First());
            yield return CosmeticStage.Settle(0.3f);
            CoinPurse there = stage.Part<CoinPurse>("shopCoins");
            Assert.AreEqual("45", there.Number + there.Change, "What came before is no news here");
            Assert.AreEqual(Purse.Q(className: "purse__number").resolvedStyle.color, there.Q(className: "purse__number").resolvedStyle.color, "The coins look different here");
            Assert.IsTrue(game.Wallet.Pay(20));
            Assert.AreEqual("45 -20", there.Number + " " + there.Change);
            yield return CosmeticStage.Settle(0.4f);
            StyleCapture.Shot("spent");
            yield return SettingsStage.Until(() => there.Change == "", 2f);
            Assert.AreEqual("25", there.Number);
        }

        [UnityTest]
        public IEnumerator TheReasonIsBesideTheCoinsAndInTheLogButInNoToast()
        {
            CoinRules rules = game.Wallet.Rules;
            int said = game.Hud.Toasts.Count;
            GaveBack(game.Level.People[0]);
            Assert.AreEqual("+" + rules.GivingBack + " " + rules.GivingBackReason, Purse.Change);
            yield return CosmeticStage.Settle(0.4f);
            StyleCapture.Shot("gain_reason");
            Assert.LessOrEqual(game.Hud.Toasts.Count, said, "The same is said in the other corner");
            Assert.AreEqual(string.Format(rules.GivingBackText, rules.GivingBack), game.Hud.Toasts.History.Last().Text);
            game.Wallet.Add(5);
            Assert.AreEqual("+" + (rules.GivingBack + 5), Purse.Change, "The reason is not true for all of them");
        }

        [UnityTest]
        public IEnumerator TheCornersMakeRoomForEveryCard()
        {
            game.Options.Map = game.Options.Job = HudShow.Always;
            yield return CosmeticStage.Settle(1f);
            VisualElement[] corners = { hud.Q("map"), hud.Q("job"), Purse };
            var cards = new (string Name, System.Action Open)[]
            {
                ("shop", () => game.Menus.ShowShop(ShopCounter.Placed.First())),
                ("found", () => game.Menus.ShowFound(stage.Cap)),
                ("treehouse", () => game.Home.Page.Open(game)),
                ("wardrobe", () => Menu("openWardrobe")),
                ("settings", () => Menu("openSettings")),
                ("log", () => Menu("openLog")),
            };
            foreach (var (name, open) in cards)
            {
                open();
                yield return CosmeticStage.Settle(0.5f);
                Assert.IsTrue(ConceptRuntime.Paused, name + " did not open");
                foreach (VisualElement corner in corners)
                {
                    Assert.IsFalse(UiScreen.IsShown(corner), corner.name + " is still there with " + name);
                }
                if (game.IsHomeOpen)
                {
                    game.Home.Page.Close();
                }
                game.Menus.Resume();
                yield return CosmeticStage.Settle(1f);
                Assert.IsTrue(UiScreen.IsShown(corners[0]), "The map does not come back after " + name);
                Assert.IsTrue(UiScreen.IsShown(corners[1]), "The job does not come back after " + name);
            }
            game.Menus.Open();
            yield return CosmeticStage.Settle(0.5f);
            Assert.IsTrue(corners.All(UiScreen.IsShown), "The small pause card leaves the corners alone");
        }

        private void Menu(string button)
        {
            game.Menus.Open();
            UiPress.Submit(stage.Menus.Q(button));
        }

        private void GaveBack(Townsperson owner) => typeof(SandboxGame).GetMethod("TellGaveBack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(game, new object[] { owner });
    }
}
