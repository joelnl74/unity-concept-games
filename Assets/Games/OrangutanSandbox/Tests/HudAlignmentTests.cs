using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Lays out every screen of the town in four windows with normal and with the largest text, and measures whether things
    /// line up. The pages of the first screen are measured the same way in PrivateGamePictureTests. With OSB_SHOTS set it
    /// also saves pictures.
    /// </summary>
    public class HudAlignmentTests
    {
        private static readonly Vector2Int[] Windows = { new(1280, 800), new(1920, 1080), new(3840, 2160), new(2560, 1080) };
        private static readonly int[] Texts = { 100, 150 };
        private static readonly string[] Blocks = { "job", "map", "purse", "banner", "hint", "promptCard", "speechCard" };
        // what a card must never lie on
        private static readonly string[] Corners = { "job", "map", "purse", "hint" };

        private readonly CosmeticStage stage = new();
        private SandboxGame game;
        private VisualElement hud, menus;

        private VisualElement HomeRoot => game.Home.Page.GetComponent<UIDocument>().rootVisualElement;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return stage.Open();
            game = stage.Game;
            hud = game.Hud.GetComponent<UIDocument>().rootVisualElement;
            menus = stage.Menus;
        }

        [TearDown]
        public void Close()
        {
            if (game != null && game.IsHomeOpen)
            {
                game.Home.Page.Close();
            }
            PanelShot.Release();
            stage.Close();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryScreenLinesUp()
        {
            stage.GiveAll();
            game.Wallet.Add(45);
            game.Options.Map = game.Options.Job = HudShow.Always;
            var bad = new List<string>();
            var states = new (string Name, System.Func<IEnumerator> Make)[]
            {
                ("hud", Busy),
                ("pause", () => Menu("")),
                ("sound", () => Settings(0)),
                ("display", () => Settings(1)),
                ("access", () => Settings(2)),
                ("camera", () => Settings(3)),
                ("controls", () => Settings(4)),
                ("log", () => Menu("openLog")),
                ("invite", Invite),
                ("question", Question),
                ("found", Found),
                ("pack empty", () => Pack(BackpackTab.Items, 0, false)),
                ("pack items", () => Pack(BackpackTab.Items, 0, true)),
                ("pack head", () => Pack(BackpackTab.Clothes, 0, false)),
                ("pack feet", () => Pack(BackpackTab.Clothes, 4, false)),
                ("pack hidden", () => Pack(BackpackTab.Collection, 0, false)),
                ("pack clothes", () => Pack(BackpackTab.Collection, 1, false)),
                ("pack home", () => Pack(BackpackTab.Collection, 2, false)),
                ("pack lost", () => Pack(BackpackTab.Collection, 3, false)),
                ("pack stunts", () => Pack(BackpackTab.Collection, 4, false)),
                ("pack photos", () => Pack(BackpackTab.Collection, 5, false)),
                ("shop buy", () => Shop("Books", false)),
                ("shop many", () => Shop("Outfitter", false)),
                ("shop sell", () => Shop("Outfitter", true)),
                ("treehouse", () => Home(0)),
                ("treehouse place", () => Home(1)),
            };
            foreach (var (name, make) in states)
            {
                yield return make();
                yield return CosmeticStage.Settle(0.6f);
                foreach (int text in Texts)
                {
                    foreach (Vector2Int window in Windows)
                    {
                        game.Options.TextSize = text;
                        PanelShot.Stay(window.x, window.y);
                        if (name == "hud")
                        {
                            yield return Busy();
                        }
                        yield return CosmeticStage.Settle(0.25f);
                        var check = new UiAlignment(window.y);
                        Measure(check);
                        string at = name + " " + window.x + "x" + window.y + " " + text + " %: ";
                        bad.AddRange(check.Problems.Select(p => at + p));
                        if (text == 100 && window.x == 1920 || text == 150 && window.x == 1280)
                        {
                            StyleCapture.Shot("align_" + name.Replace(' ', '_') + "_" + window.x + "x" + window.y + "_" + text, window.x, window.y);
                        }
                    }
                }
                game.Options.TextSize = 100;
                Leave();
                yield return CosmeticStage.Settle(0.3f);
            }
            if (StyleCapture.Active)
            {
                System.IO.Directory.CreateDirectory(StyleCapture.Folder);
                System.IO.File.WriteAllLines(System.IO.Path.Combine(StyleCapture.Folder, "alignment.txt"), bad);
            }
            Assert.IsEmpty(bad, bad.Count + " things do not line up:\n" + string.Join("\n", bad.Take(80)));
        }

        /// <summary>However many coins there are, they stay on the middle axis of the map.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator TheCoinsStayOverTheMiddleOfTheMap()
        {
            game.Options.Map = HudShow.Always;
            var bad = new List<string>();
            foreach (int coins in new[] { 5, 45, 12345, PlayerProfile.MostCoins })
            {
                foreach (int text in Texts)
                {
                    foreach (Vector2Int window in Windows)
                    {
                        game.Options.TextSize = text;
                        PanelShot.Stay(window.x, window.y);
                        game.Cosmetics.Store.Commit(profile => profile.AddCoins(-PlayerProfile.MostCoins));
                        yield return null;
                        game.Wallet.Add(coins);
                        yield return SettingsStage.Until(() => Part<CoinPurse>("purse").Change == "", 3f);      // the number itself, not the sign beside it
                        yield return CosmeticStage.Settle(0.3f);
                        Assert.AreEqual(coins.ToString(), Part<CoinPurse>("purse").Number);
                        var check = new UiAlignment(window.y);
                        Rect purse = Part("purse").worldBound, map = Part("map").worldBound;
                        check.Same("middle axis", ("purse", purse.center.x), ("map", map.center.x));
                        check.Inside(hud.Q("safe").worldBound, "purse", purse);
                        bad.AddRange(check.Problems.Select(p => coins + " coins, " + window + " " + text + " %: " + p));
                        if (window.x == 1920)
                        {
                            StyleCapture.Shot("purse_" + coins + "_" + text, window.x, window.y);
                        }
                    }
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));

            // without a map they are alone in that corner and stand in it like everything else
            game.Options.Map = HudShow.Off;
            game.Options.TextSize = 100;
            game.Wallet.Pay(1);
            yield return CosmeticStage.Settle(1f);
            Rect safe = hud.Q("safe").worldBound, alone = Part("purse").worldBound;
            Assert.IsTrue(UiScreen.IsShown(Part("purse")));
            Assert.AreEqual(safe.xMin, alone.xMin, 1f);
            Assert.AreEqual(safe.yMax, alone.yMax, 1f);
        }

        // ------------------------------------------------------------------ measuring
        private T Part<T>(string name) where T : VisualElement => hud.Q<T>(name);

        private VisualElement Part(string name) => hud.Q(name);

        private List<(string Name, Rect Box)> Shown(IEnumerable<string> names) => names.Select(n => (n, e: Part(n))).Where(b => UiScreen.IsShown(b.e)).Select(b => (b.n, b.e.worldBound)).ToList();

        private void Measure(UiAlignment check)
        {
            check.Check(hud);
            Rect safe = hud.Q("safe").worldBound;
            var blocks = Shown(Blocks);
            blocks.AddRange(hud.Query(className: "toast").Where(UiScreen.IsShown).ToList().Select((e, i) => ("toast " + i, e.worldBound)));
            VisualElement sign = hud.Q(className: "purse__change");
            if (UiScreen.IsShown(sign))
            {
                blocks.Add(("coins that came", sign.worldBound));
            }
            foreach (var (name, box) in blocks)
            {
                check.Inside(safe, name, box);
            }
            check.Apart(blocks);
            Lines(check, safe, blocks);
            VisualElement open = game.IsHomeOpen ? HomeRoot : game.Menus.IsOpen ? menus : null;
            if (open == null)
            {
                return;
            }
            check.Check(open);
            VisualElement card = open.Query().Where(e => (e.ClassListContains("card") || e.ClassListContains("wear")) && UiScreen.IsShown(e)).First();
            VisualElement help = open.Query(className: "help").Where(UiScreen.IsShown).First();
            var own = new List<(string, Rect)> { ("card", card.worldBound), ("help", help.worldBound) };
            foreach (var (name, box) in own)
            {
                check.Inside(safe, name, box);
            }
            var others = Shown(Corners);
            others.AddRange(blocks.Where(b => b.Name.StartsWith("toast")));
            foreach (var other in others)
            {
                check.Apart(new[] { ("card", card.worldBound), other });
                check.Apart(new[] { ("help", help.worldBound), other });
            }
            check.Apart(own);
            if (OutOfView(open) is { } hidden)
            {
                check.Add(hidden);
            }
            check.Same("middle of the line of keys", ("help", help.worldBound.center.x), ("screen", safe.center.x));
            check.Same("bottom of the line of keys", ("help", help.worldBound.yMax), ("screen", safe.yMax));
        }

        /// <summary>What has the focus must be there from top to bottom.</summary>
        private static string OutOfView(VisualElement open)
        {
            VisualElement focused = UiPress.Focused(open);
            ScrollView scroll = focused?.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null)
            {
                return null;
            }
            Rect box = (focused.Q(className: "tile__plate") ?? focused).worldBound, view = scroll.contentViewport.worldBound;
            return box.yMin >= view.yMin - 1.5f && box.yMax <= view.yMax + 1.5f ? null : focused.name + " has the focus and is cut off, " + box + " in " + view;
        }

        /// <summary>The edges and axes the parts of the HUD share.</summary>
        private static void Lines(UiAlignment check, Rect safe, List<(string Name, Rect Box)> blocks)
        {
            void Same(string what, System.Func<Rect, float> of, params string[] names)
            {
                var all = blocks.Where(b => names.Contains(b.Name)).Select(b => (b.Name, of(b.Box))).Append(("safe area", of(safe))).ToArray();
                check.Same(what, all);
            }
            Same("left edge", r => r.xMin, "job", "map");
            Same("right edge", r => r.xMax, "toast 0", "toast 1", "toast 2");
            Same("top edge", r => r.yMin, "job", "toast 0");
            Same("bottom edge", r => r.yMax, "map", "hint");
            Same("middle of the screen", r => r.center.x, "banner", "hint");
            var corner = blocks.Where(b => b.Name == "map" || b.Name == "purse").Select(b => (b.Name, b.Box.center.x)).ToArray();
            if (corner.Length > 1)
            {
                check.Same("middle axis of the corner", corner);
            }
        }

        // ------------------------------------------------------------------ screens
        private void Leave()
        {
            game.Menus.ShowInvite(null, null);
            UiPlayers.Set(game, false, true);
            if (game.IsHomeOpen)
            {
                game.Home.Page.Close();
            }
            game.Menus.Resume();
            if (game.Ape.Carried != null)
            {
                PropItem held = game.Ape.Carried;
                game.Ape.Forget(held);
                held.SendHome();
            }
        }

        /// <summary>Every part of the HUD at the same time.</summary>
        private IEnumerator Busy()
        {
            Townsperson who = game.Level.People[0];
            game.Hud.Banner("CART > ROOFTOP > CART!", "4 holds in 6.2 s   New best!");
            game.Hud.Speech(who, "Hey! That is my sandwich, you furry thief!");
            game.Hud.Hint("Drive the cart, pick things up", 3f, HudAction.Interact);
            if (game.Hud.Toasts.Count == 0)
            {
                game.Toast("The town council would like a word.", ToastKind.Warning, 60f);
                game.Toast("Cart delivered to the nearest bit of road.", ToastKind.Info, 60f);
            }
            game.Wallet.Add(5);
            StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -4f), who.transform.position + Vector3.up * 1.4f, 50f);
            yield return StyleCapture.Wait(0.35f);
        }

        private IEnumerator Menu(string button)
        {
            StyleCapture.Release();
            game.Menus.Open();
            yield return null;
            if (button != "")
            {
                UiPress.Submit(menus.Q(button));
            }
        }

        private IEnumerator Settings(int page)
        {
            yield return Menu("openSettings");
            game.Menus.Settings.Open(page);
        }

        private IEnumerator Invite()
        {
            UiPlayers.Set(game, true, true);
            game.Menus.ShowInvite("K7M 2QX", "K7M 2QX");
            yield return Menu("");
        }

        private IEnumerator Question()
        {
            yield return Invite();
            UiPress.Submit(menus.Q("quit"));
        }

        private IEnumerator Found()
        {
            game.Menus.ShowFound(stage.Cap);
            yield return null;
        }

        private IEnumerator Shop(string name, bool sells)
        {
            game.Menus.ShowShop(ShopCounter.Placed.First(c => c.Shop.name == name));
            yield return null;
            if (sells)
            {
                game.Menus.TurnPage(1);
            }
        }

        /// <summary>With things in hand and on the rack, or without.</summary>
        private IEnumerator Pack(BackpackTab tab, int place, bool hasThings)
        {
            PackStage.Rack(game, hasThings ? 3 : 0);
            if (hasThings)
            {
                game.Ape.Receive(PackStage.Loose(game, "prop.banana"));
                yield return StyleCapture.Wait(0.3f);       // it takes a moment to get into the hand
            }
            game.Menus.ToggleBackpack();
            yield return null;
            UiPress.Submit(menus.Q("pack" + tab));
            string row = tab == BackpackTab.Clothes ? "wardrobeTab" : "collectionTab";
            if (tab != BackpackTab.Items)
            {
                UiPress.Submit(menus.Q(row + place));
            }
            game.Menus.Backpack.First.Focus();
        }

        private IEnumerator Home(int tab)
        {
            Assert.IsNotNull(game.Home, "There is no treehouse in the town");
            game.Home.Page.Open(game);
            yield return null;
            for (int i = 0; i < tab; i++)
            {
                UiPress.Move(HomeRoot, NavigationMoveEvent.Direction.Next);
            }
        }
    }
}
