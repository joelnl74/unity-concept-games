using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Is = UnityEngine.TestTools.Constraints.Is;
using Move = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// HUD and menus through the visual tree, driven only by the events a keyboard or controller makes. OSB_SHOTS saves a
    /// picture of every state.
    /// </summary>
    public class SandboxUiTests
    {
        static readonly Vector2Int[] Sizes =
        {
            new(1280, 720), new(1280, 800), new(1672, 941), new(1920, 1080), new(2560, 1440), new(3840, 2160), new(2560, 1080)
        };

        SandboxGame game;
        VisualElement hud, menus;
        float master;
        bool shake;

        [SetUp]
        public void Remember()
        {
            master = ConceptSettings.Master;
            shake = ConceptSettings.ScreenShake;
        }

        [TearDown]
        public void Restore()
        {
            PanelShot.Release();
            Time.captureFramerate = 0;
            ConceptRuntime.SetPaused(false);
            ConceptSettings.Master = master;
            ConceptSettings.ScreenShake = shake;
        }

        IEnumerator Load()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Options.StopSaving();      // the player's own settings stay as they are
            game.Options.Reset();
            hud = game.Hud.GetComponent<UIDocument>().rootVisualElement;
            menus = game.Menus.GetComponent<UIDocument>().rootVisualElement;
        }

        static IEnumerator Real(float seconds) { for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return null; }
        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Under the awning, looking up at a hold.</summary>
        IEnumerator StandAtAHold()
        {
            game.Ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            game.Ape.ExternalMove = Vector3.zero;
            yield return StyleCapture.Wait(1f);
            Assert.IsTrue(game.Ape.MarksTarget && game.Ape.Target != null, "No hold in reach here");
        }

        string Prompt() => UiScreen.IsShown(hud.Q("promptCard")) ? hud.Q<KeyChip>("promptKey").Text + " " + hud.Q<Label>("promptText").text : null;

        Vector2 PinAt(string name) => hud.Q(name).worldTransform.MultiplyPoint3x4(Vector3.zero);

        // ------------------------------------------------------------------ HUD
        [UnityTest]
        public IEnumerator PromptIsPinnedToTheHold()
        {
            yield return Load();
            yield return StandAtAHold();
            Assert.AreEqual("Space Grab", Prompt());
            foreach (var size in Sizes)
            {
                PanelShot.Stay(size.x, size.y);
                yield return Frames(4);
                var v = game.Cam.Cam.WorldToViewportPoint(game.Ape.TargetPoint);
                var panel = hud.panel.visualTree.layout.size;
                Assert.Less((PinAt("prompt") - new Vector2(v.x * panel.x, (1f - v.y) * panel.y)).magnitude, 1f, size.ToString());
                Assert.AreEqual(size.y / 1080f, size.x / panel.x, 0.002f, "The panel does not scale with the height");
                if (StyleCapture.Active)
                {
                    // and in the picture itself: the white point is where the hold is
                    var picture = StyleCapture.Read(size.x, size.y);
                    var c = picture.GetPixel(Mathf.RoundToInt(v.x * size.x), Mathf.RoundToInt(v.y * size.y));
                    Assert.Greater(Mathf.Min(c.r, c.g, c.b), 0.85f, size + ": no white point on the hold in the picture");
                    Object.Destroy(picture);
                }
            }
            PanelShot.Release();
            yield return Frames(3);
            var card = hud.Q("promptCard").worldBound;
            var point = PinAt("prompt");
            Assert.IsTrue(card.xMin > point.x && card.yMax < point.y, "The card covers the hold");
        }

        [UnityTest]
        public IEnumerator PromptStaysOnScreenAndPointsToItsSide()
        {
            yield return Load();
            yield return StandAtAHold();
            game.Cam.enabled = false;
            var cam = game.Cam.Cam.transform;
            var eye = cam.position;
            var target = game.Ape.TargetPoint;
            foreach (int side in new[] { -1, 1 })
            {
                cam.position = eye;
                cam.LookAt(target);
                cam.Rotate(0f, side * -120f, 0f, Space.World);     // now behind the camera, on that side
                Assert.Less(cam.InverseTransformPoint(target).z, 0f);
                yield return Frames(3);
                Assert.IsNotNull(Prompt(), "A hold in reach keeps its prompt when the camera looks away");
                var safe = hud.Q("safe").worldBound;
                var card = hud.Q("promptCard").worldBound;
                Assert.IsTrue(card.xMin >= safe.xMin - 1f && card.xMax <= safe.xMax + 1f && card.yMin >= safe.yMin - 1f && card.yMax <= safe.yMax + 1f, card + " leaves " + safe);
                Assert.AreEqual(side, card.center.x > safe.center.x ? 1 : -1, "The prompt is on the wrong side");
            }
            cam.position = eye;
            cam.LookAt(target);
            cam.Rotate(0f, 0f, 0f);
            cam.position += cam.right * -0.01f;
            game.Cam.Cam.fieldOfView = 60f;
            cam.rotation = Quaternion.LookRotation(target - eye) * Quaternion.Euler(28f, 0f, 0f);       // at the very top edge
            yield return Frames(3);
            Assert.GreaterOrEqual(hud.Q("promptCard").worldBound.yMin, hud.Q("safe").worldBound.yMin - 1f);
        }

        [UnityTest]
        public IEnumerator PromptFollowsTheDeviceAtOnce()
        {
            yield return Load();
            yield return StandAtAHold();
            // the fixed names, so that every device can be shown without plugging it in
            var keys = game.Hud.GetComponent<ActionLabels>();
            game.Hud.Labels = keys;
            var chip = hud.Q<KeyChip>("promptKey");
            Assert.AreEqual("Space Grab", Prompt());
            keys.Use(PromptDevice.Xbox);
            Assert.AreEqual("A Grab", Prompt());
            Assert.IsTrue(chip.ClassListContains("osb-chip--xbox") && !chip.ClassListContains("osb-chip--keyboard"));
            yield return Frames(2);
            StyleCapture.Shot("prompt_xbox");
            keys.Use(PromptDevice.PlayStation);
            Assert.AreEqual("Cross Grab", Prompt());
            Assert.AreEqual(VectorShapeKind.Cross, chip.Q<VectorShape>().Kind);
            yield return Frames(2);
            StyleCapture.Shot("prompt_playstation");
            keys.Use(PromptDevice.Generic);
            Assert.AreEqual("A Grab", Prompt());
            keys.Use(PromptDevice.KeyboardMouse);
            keys.Rebind(PromptDevice.KeyboardMouse, new ActionGlyph(HudAction.Traverse, "F"));
            Assert.AreEqual("F Grab", Prompt());
            keys.ClearRebinds();
            foreach (PromptDevice d in System.Enum.GetValues(typeof(PromptDevice)))
            {
                keys.Use(d);
                foreach (HudAction a in System.Enum.GetValues(typeof(HudAction)))
                    if (a != HudAction.None) Assert.AreNotEqual("?", keys.GlyphOf(a).Text, d + " has no name for " + a);
            }
        }

        [UnityTest]
        public IEnumerator BannerShowsAndLeaves()
        {
            yield return Load();
            var banner = hud.Q("banner");
            Assert.IsFalse(UiScreen.IsShown(banner));
            game.Hud.Banner("CART > ROOFTOP > CART!", "4 holds in 6.2 s");
            yield return StyleCapture.Wait(0.5f);
            Assert.IsTrue(UiScreen.IsShown(banner));
            Assert.AreEqual("CART > ROOFTOP > CART!", hud.Q<Label>("bannerTitle").text);
            Assert.AreEqual(1f, banner.resolvedStyle.scale.value.x, 0.01f);
            float wide = banner.layout.width;
            game.Hud.Banner("Hi", "");
            yield return StyleCapture.Wait(0.3f);
            Assert.Less(banner.layout.width, wide * 0.5f, "The plate does not follow the text");
            Assert.IsFalse(UiScreen.IsShown(hud.Q("bannerText")));
            yield return StyleCapture.Wait(4f);
            Assert.IsFalse(UiScreen.IsShown(banner), "The banner never leaves");
        }

        [UnityTest]
        public IEnumerator SpeechHangsOverTheSpeaker()
        {
            yield return Load();
            var who = game.Level.People[0];
            StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -4f), who.transform.position + Vector3.up * 1.4f, 50f);
            game.Hud.Speech(who, "Hey! That is my sandwich, you furry thief!");
            yield return StyleCapture.Wait(0.4f);
            var card = hud.Q("speechCard").worldBound;
            var v = game.Cam.Cam.WorldToViewportPoint(who.transform.position + Vector3.up * 2f);
            var panel = hud.panel.visualTree.layout.size;
            Assert.IsTrue(UiScreen.IsShown(hud.Q("speechCard")));
            Assert.AreEqual(v.x * panel.x, card.center.x, 25f, "The balloon is not over the speaker");
            Assert.Less(card.yMax, (1f - v.y) * panel.y + 15f);
            var cam = game.Cam.Cam.transform;
            for (int side = -1; side <= 1; side += 2)       // the speaker walks out of the picture
            {
                cam.LookAt(who.transform.position + Vector3.up * 1.4f);
                cam.Rotate(0f, side * 38f, 0f, Space.World);
                yield return Frames(2);
                card = hud.Q("speechCard").worldBound;
                var safe = hud.Q("safe").worldBound;
                Assert.IsTrue(card.xMin >= safe.xMin - 1f && card.xMax <= safe.xMax + 1f, card + " leaves " + safe);
            }
            yield return StyleCapture.Wait(3f);
            Assert.IsFalse(UiScreen.IsShown(hud.Q("speechCard")));
        }

        /// <summary>Also in the first frame of new words, when the balloon still has the width of the old ones.</summary>
        [UnityTest]
        public IEnumerator SpeechStaysOnScreenWhenTheWordsChange()
        {
            yield return Load();
            var who = game.Level.People[0];
            var card = hud.Q("speechCard");
            var cam = game.Cam.Cam.transform;
            var bad = new List<string>();
            PanelShot.Stay(1280, 800);
            for (int side = -1; side <= 1; side += 2)
            {
                StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -4f), who.transform.position + Vector3.up * 1.4f, 50f);
                cam.LookAt(who.transform.position + Vector3.up * 1.4f);
                cam.Rotate(0f, side * 34f, 0f, Space.World);
                yield return StyleCapture.Wait(4.5f);
                var safe = hud.Q("safe").worldBound;
                foreach (var words in new[] { "Hey!", "Hey! That is my sandwich, you furry thief!", "Hm.", "Excuse me, would you please put that bin back where you found it, right now?" })
                {
                    game.Hud.Speech(who, words);
                    for (int i = 0; i < 6; i++)
                    {
                        yield return null;
                        var box = card.worldBound;
                        if (UiScreen.IsShown(card) && (box.xMin < safe.xMin - 1f || box.xMax > safe.xMax + 1f))
                        {
                            bad.Add("frame " + i + " of \"" + words + "\": " + box + " leaves " + safe);
                        }
                    }
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>The words end just as the clock stops, and then the window gets another size.</summary>
        [UnityTest]
        public IEnumerator SpeechStaysOnScreenInAPauseToo()
        {
            yield return Load();
            var who = game.Level.People[0];
            var card = hud.Q("speechCard");
            var cam = game.Cam.Cam.transform;
            var bad = new List<string>();
            foreach (bool isFading in new[] { false, true })
            {
                PanelShot.Stay(1280, 720);
                StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -4f), who.transform.position + Vector3.up * 1.4f, 50f);
                cam.LookAt(who.transform.position + Vector3.up * 1.4f);
                cam.Rotate(0f, -34f, 0f, Space.World);
                yield return StyleCapture.Wait(0.3f);
                game.Hud.Speech(who, "Hey! That is my sandwich, you furry thief!");
                yield return StyleCapture.Wait(0.5f);
                for (float end = Time.time + 5f; isFading && Time.time < end && hud.Q("speech").style.opacity.value > 0.99f;)
                {
                    yield return null;
                }
                Assert.Greater(hud.Q("speech").style.opacity.value, 0f, "It is gone before the clock stops");
                ConceptRuntime.SetPaused(true);
                PanelShot.Stay(1280, 800);
                yield return Frames(4);
                var box = card.worldBound;
                var safe = hud.Q("safe").worldBound;
                if (UiScreen.IsShown(card) && (box.xMin < safe.xMin - 1f || box.xMax > safe.xMax + 1f))
                {
                    bad.Add((isFading ? "fading: " : "speaking: ") + box + " leaves " + safe);
                }
                ConceptRuntime.SetPaused(false);
                yield return StyleCapture.Wait(3f);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest]
        public IEnumerator JobAndMapComeWhenTheyMatter()
        {
            yield return Load();
            var job = hud.Q("job");
            var map = hud.Q("map");
            Assert.IsTrue(UiScreen.IsShown(job) && UiScreen.IsShown(map));
            yield return StyleCapture.Wait(15f);
            Assert.IsFalse(UiScreen.IsShown(job), "The job stays although nothing changed");
            Assert.IsFalse(UiScreen.IsShown(map), "The map stays although nobody moves");
            game.Ape.ExternalMove = Vector3.right;
            yield return StyleCapture.Wait(1f);
            game.Ape.ExternalMove = Vector3.zero;
            Assert.IsTrue(UiScreen.IsShown(map));
            Assert.IsFalse(UiScreen.IsShown(job));
            game.Hud.ShowJob();
            yield return StyleCapture.Wait(0.5f);
            Assert.IsTrue(UiScreen.IsShown(job), "The job does not come when asked for");
            game.Options.Map = HudShow.Off;
            game.Options.Job = HudShow.Off;
            yield return StyleCapture.Wait(1f);
            Assert.IsFalse(UiScreen.IsShown(job) || UiScreen.IsShown(map));
            game.Options.Map = game.Options.Job = HudShow.Always;
            yield return StyleCapture.Wait(14f);
            Assert.IsTrue(UiScreen.IsShown(job) && UiScreen.IsShown(map));
        }

        [UnityTest]
        public IEnumerator HintsComeOneAtATimeAndGoOnceDone()
        {
            yield return Load();
            var hint = hud.Q<Label>("hintText");
            yield return StyleCapture.Wait(0.5f);
            Assert.AreEqual("Move", hint.text);
            Assert.AreEqual("WASD", hud.Q<KeyChip>("hintKey").Text);
            game.Ape.ExternalMove = Vector3.right;
            yield return StyleCapture.Wait(2.5f);
            game.Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual("Jump and grab a hold", hint.text);
            game.Ape.HangFrom(game.Level.Grips[0]);
            yield return StyleCapture.Wait(0.5f);
            Assert.IsNull(game.Hud.HintShown, "Hanging there, nothing can be picked up");
            game.Ape.Teleport(game.Cart.SeatPosition + Vector3.right * 4f);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual("Drive the cart, pick things up", hint.text);
            game.Ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return StyleCapture.Wait(1.5f);
            Assert.AreEqual(ApeState.Cart, game.Ape.State);
            Assert.AreEqual("Accelerate", hint.text, "The first time at the wheel comes with its own hints");
            game.Ape.Teleport(game.Cart.SeatPosition + Vector3.right * 4f);
            yield return StyleCapture.Wait(1f);
            Assert.IsFalse(UiScreen.IsShown(hint), "They stay after getting out");
        }

        [UnityTest]
        public IEnumerator ToastsStackAndAreLogged()
        {
            yield return Load();
            game.Toast("One", ToastKind.Info, 1f);
            game.Toast("Two", ToastKind.Warning, 1f);
            game.Toast("Two", ToastKind.Warning, 1f);
            yield return Frames(3);
            var shown = hud.Query<Label>(className: "toast__text").ToList().Where(UiScreen.IsShown).Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "Two", "One" }, shown);
            Assert.AreEqual(3, game.Hud.Toasts.History.Count);
            for (int i = 0; i < 9; i++) game.Toast("Toast " + i, ToastKind.Good, 1f);
            Assert.AreEqual(3, game.Hud.Toasts.Count, "More than three at once cover the view");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Frames(2);
            Assert.AreEqual(0, game.Hud.Toasts.Count);
        }

        [UnityTest]
        public IEnumerator NothingIsAllocatedWhileNothingChanges()
        {
            yield return Load();
            yield return StandAtAHold();
            game.Ape.ExternalMove = Vector3.zero;
            yield return StyleCapture.Wait(1f);
            var late = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), game.Hud, typeof(SandboxHud).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance));
            var menu = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), game.Menus, typeof(SandboxMenus).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance));
            late();
            menu();
            Assert.That(() => { for (int i = 0; i < 100; i++) { late(); menu(); } }, Is.Not.AllocatingGCMemory());
            var cam = game.Cam.Cam.transform;
            game.Cam.enabled = false;
            Assert.That(() => { for (int i = 0; i < 100; i++) { cam.Rotate(0f, 0.05f, 0f); late(); } }, Is.Not.AllocatingGCMemory(), "Moving the prompt makes garbage");
        }

        [UnityTest]
        public IEnumerator ASecondPlayerCanHaveASecondHud()
        {
            yield return Load();
            var second = Object.Instantiate(game.Hud, game.transform);
            var eye = new GameObject("Second camera").AddComponent<Camera>();
            eye.transform.position = game.Cart.SeatPosition + new Vector3(0f, 2f, -5f);
            eye.transform.LookAt(game.Cart.SeatPosition);
            second.Init(game);
            second.Follow(game.Ape, eye);
            second.PhotographMap();
            second.Objective("Second", "Only here");
            game.Ape.Teleport(game.Cart.transform.position + new Vector3(1.4f, 0.3f, 0f));
            yield return StyleCapture.Wait(0.6f);
            var other = second.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual("Second", other.Q<Label>("jobTitle").text);
            Assert.AreNotEqual("Second", hud.Q<Label>("jobTitle").text);
            Assert.IsTrue(game.Ape.NearCart);
            var a = hud.Q("prompt").worldTransform.MultiplyPoint3x4(Vector3.zero);
            var b = other.Q("prompt").worldTransform.MultiplyPoint3x4(Vector3.zero);
            Assert.Greater((a - b).magnitude, 5f, "Both prompts use the same camera");
            game.Options.TextSize = 150;
            Assert.IsTrue(other.ClassListContains("osb-text-150"));
            Object.Destroy(second.gameObject);
            Object.Destroy(eye.gameObject);
            yield return null;
            game.Options.TextSize = 100;
        }

        // ------------------------------------------------------------------ menus
        VisualElement Focused => UiPress.Focused(menus);
        void Press(Move direction) => UiPress.Move(menus, direction);
        void Submit() => UiPress.Submit(Focused);

        [UnityTest]
        public IEnumerator PauseWorksWithKeysOrAControllerAlone()
        {
            yield return Load();
            Assert.IsNull(EventSystem.current, "A uGUI EventSystem switches off UI Toolkit's own input");
            Assert.AreEqual(0, Object.FindObjectsByType<Canvas>().Length, "Some uGUI is still there");
            game.ToggleMenu();
            Assert.AreEqual(MenuScreen.Pause, game.Menus.Screen);
            Assert.IsTrue(ConceptRuntime.Paused && game.InputBlocked);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(UiScreen.IsShown(hud.Q("promptCard")));
            Assert.AreEqual("resume", Focused.name, "The focus starts on the safe choice");
            game.ToggleMenu();
            Assert.AreEqual(MenuScreen.Pause, game.Menus.Screen, "The same press closed it again");
            yield return Frames(3);
            Assert.IsFalse(UiScreen.IsShown(hud.Q("hint")), "The hint lies behind the keys of the menu");
            Press(Move.Up);
            Assert.AreEqual("quit", Focused.name, "The list does not wrap");
            Press(Move.Down);
            Press(Move.Down);
            Assert.AreEqual("openSettings", Focused.name);
            Submit();
            Assert.AreEqual(MenuScreen.Settings, game.Menus.Screen);
            Assert.AreEqual("soundTab", Focused.name);
            yield return Frames(3);

            Press(Move.Down);
            Assert.AreEqual("master", Focused.name);
            ConceptSettings.Master = 0.5f;
            Press(Move.Right);
            Assert.AreEqual(0.55f, ConceptSettings.Master, 0.001f);
            Press(Move.Left);
            Press(Move.Left);
            Assert.AreEqual(0.45f, ConceptSettings.Master, 0.001f);
            Assert.AreEqual("45 %", ((OptionRow)Focused).Value);

            Press(Move.Next);
            Press(Move.Next);
            Assert.AreEqual("accessTab", Focused.name);
            Press(Move.Down);
            Press(Move.Right);
            Press(Move.Right);
            Assert.AreEqual(120, game.Options.TextSize);
            Assert.IsTrue(menus.ClassListContains("osb-text-120") && hud.ClassListContains("osb-text-120"));
            Press(Move.Down);
            Submit();
            Assert.IsTrue(game.Options.HighContrast && menus.ClassListContains("osb-high-contrast"));
            Press(Move.Down);
            Submit();
            ConceptSettings.ScreenShake = true;
            Assert.IsFalse(game.ShakeAllowed, "Reduce motion leaves the screen shake on");
            StringAssert.StartsWith("Off", menus.Q<OptionRow>("shake").Value);

            UiPress.Cancel(menus);
            Assert.AreEqual(MenuScreen.Pause, game.Menus.Screen);
            Assert.AreEqual("openSettings", Focused.name, "The focus does not come back to where it was");
            yield return Frames(3);
            Press(Move.Down);
            Submit();
            Assert.AreEqual(MenuScreen.Log, game.Menus.Screen);
            yield return Frames(3);
            UiPress.Cancel(menus);
            yield return Frames(3);
            UiPress.Cancel(menus);
            Assert.AreEqual(MenuScreen.None, game.Menus.Screen);
            Assert.IsFalse(ConceptRuntime.Paused || game.InputBlocked);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNull(Focused, "A hidden button keeps the focus and would take the next press");
        }

        [UnityTest]
        public IEnumerator EveryPageCanBeReachedAndLeft()
        {
            yield return Load();
            game.ToggleMenu();
            yield return Frames(3);
            Press(Move.Down);
            Submit();
            yield return Frames(3);
            for (int page = 0; page < 5; page++)
            {
                var tab = Focused;
                var seen = new List<string>();
                for (int i = 0; i < 40; i++)
                {
                    Press(Move.Down);
                    yield return Frames(2);
                    if (Focused == tab) break;
                    seen.Add(Focused.name);
                    var box = Focused.worldBound;
                    var view = menus.Q<ScrollView>("settingsScroll").contentViewport.worldBound;
                    if (menus.Q<ScrollView>("settingsScroll").Contains(Focused)) Assert.IsTrue(box.yMin >= view.yMin - 6f && box.yMax <= view.yMax + 6f, Focused.name + " has the focus and is out of view");
                }
                Assert.AreEqual("settingsBack", seen.Last());
                Assert.Greater(seen.Count, 3, tab.name);
                Assert.AreEqual(seen.Count, seen.Distinct().Count());
                Press(Move.Right);
            }
            Assert.AreEqual("soundTab", Focused.name);
        }

        [UnityTest]
        public IEnumerator InCoopTheMenuDoesNotStopTheWorld()
        {
            yield return Load();
            game.Menus.StopsTime = false;
            game.ToggleMenu();
            Assert.IsTrue(game.InputBlocked);
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            yield return Frames(3);
            game.ToggleMenu();
            Assert.IsFalse(game.InputBlocked);
        }

        [UnityTest]
        public IEnumerator HubMenusComeBackAfterThisGame()
        {
            yield return Load();
            game.ToggleMenu();
            yield return Frames(3);
            Press(Move.Up);
            Press(Move.Up);
            Assert.AreEqual("hub", Focused.name);
            Submit();
            yield return Frames(3);
            Assert.AreEqual("OrangutanSandbox", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "Nobody asked");
            Press(Move.Down);
            Submit();
            yield return Frames(3);
            Assert.AreEqual("Hub", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            Assert.IsNull(EventSystem.current, "A uGUI EventSystem switches off UI Toolkit's own input");
            Assert.IsFalse(ConceptRuntime.Paused);
            ConceptServices.Settings.Open(null);
            Assert.IsTrue(ConceptServices.Settings.IsOpen);
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, ConceptServices.Ensure().GetComponent<UIDocument>().rootVisualElement.Q("settings").resolvedStyle.display);
            ConceptServices.Settings.Close();
        }

        // ------------------------------------------------------------------ every state, every size
        [UnityTest, Timeout(600000)]
        public IEnumerator EverythingFitsAndCanBeRead()
        {
            yield return Load();
            var bad = new List<string>();
            var lines = new List<UiScreen.Line>();
            game.Options.Map = game.Options.Job = HudShow.Always;
            var who = game.Level.People[0];
            var states = new (string Name, System.Func<IEnumerator> Make)[]
            {
                ("hud", () => Busy(who)),
                ("pause", () => Menu(MenuScreen.Pause, 0)),
                ("sound", () => Menu(MenuScreen.Settings, 0)),
                ("display", () => Menu(MenuScreen.Settings, 1)),
                ("access", () => Menu(MenuScreen.Settings, 2)),
                ("camera", () => Menu(MenuScreen.Settings, 3)),
                ("keys", () => Controls(0)),
                ("buttons", () => Controls(1)),
                ("waiting", () => Asking("keyTraverse")),
                ("fixed", () => Asking("keyPause")),
                ("taken", Taken),
                ("log", () => Menu(MenuScreen.Log, 0)),
                ("host", HostPause),
                ("host leaving", HostLeaving),
                ("wardrobe", Wardrobe),
                ("pack items", () => Pack("packItems", null)),
                ("pack hidden", () => Pack("packCollection", "collectionTab0")),
                ("pack clothes", () => Pack("packCollection", "collectionTab1")),
                ("pack home", () => Pack("packCollection", "collectionTab2")),
                ("pack lost", () => Pack("packCollection", "collectionTab3")),
                ("pack stunts", () => Pack("packCollection", "collectionTab4")),
                ("pack photos", () => Pack("packCollection", "collectionTab5")),
                ("outfitter", () => Shop("Outfitter", false)),
                ("bakery", () => Shop("Bakery", false)),
                ("books", () => Shop("Books", false)),
                ("cafe", () => Shop("Cafe", false)),
                ("boathouse", () => Shop("Boathouse", false)),
                ("checkout", () => Shop("Market", false)),
                ("checkout sell", () => Shop("Market", true)),
            };
            foreach (var (name, make) in states)
            {
                yield return make();
                yield return Real(0.4f);
                foreach (int text in new[] { 100, 150 })
                    foreach (bool contrast in new[] { false, true })
                        foreach (var (size, edge) in Sizes.Select(s => (s, SandboxOptions.DefaultEdge)).Append((new Vector2Int(1280, 800), SandboxOptions.WidestEdge)))
                        {
                            if (name == "hud" && edge != SandboxOptions.DefaultEdge) continue;     // the menus are what fills the height
                            game.Options.TextSize = text;
                            game.Options.ScreenEdge = edge;
                            if (game.Options.HighContrast != contrast)
                            {
                                game.Options.HighContrast = contrast;
                                yield return Real(0.4f);        // the colours fade over
                            }
                            if (name == "hud") yield return Busy(who);
                            if (name == "waiting")
                            {
                                yield return make();        // gives up after some seconds
                                yield return Real(0.3f);    // the button in focus fades in
                            }
                            PanelShot.Stay(size.x, size.y);
                            yield return Frames(4);
                            string at = name + " " + size.x + "x" + size.y + " " + text + " %" + (edge != SandboxOptions.DefaultEdge ? " edge " + edge : "") + (contrast ? " high contrast" : "") + ": ";
                            var keep = size.y == 1080 && size.x == 1920 ? lines : null;
                            if (OutOfView() is { } hidden) bad.Add(at + hidden);
                            foreach (var root in edge == SandboxOptions.DefaultEdge ? new[] { hud, menus } : new[] { menus })
                            {
                                var found = new List<UiScreen.Line>();
                                bad.AddRange(UiScreen.Problems(root, root.Q("safe").worldBound, found).Select(p => at + p));
                                if (keep != null) keep.AddRange(found.Select(l => { l.Name = name + " " + text + (contrast ? " HC " : " ") + l.Name; return l; }));
                            }
                        }
                game.Options.TextSize = 100;
                game.Options.HighContrast = false;
                game.Options.ScreenEdge = SandboxOptions.DefaultEdge;
            }
            if (StyleCapture.Active)
            {
                System.IO.Directory.CreateDirectory(StyleCapture.Folder);
                System.IO.File.WriteAllLines(System.IO.Path.Combine(StyleCapture.Folder, "text.txt"), lines.Select(l => l.Size.ToString("0") + " px  " + l.Contrast.ToString("0.0") + ":1  " + l.Name + "  \"" + l.Text + "\"").Distinct());
            }
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(60)));
        }

        /// <summary>What has the focus must be there from top to bottom. The other rows of a list may be cut: they scroll.</summary>
        string OutOfView()
        {
            var focused = game.Menus.IsOpen ? Focused : null;
            var scroll = focused?.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return null;
            var box = focused.worldBound;
            var view = scroll.contentViewport.worldBound;
            return box.yMin >= view.yMin - 6f && box.yMax <= view.yMax + 6f ? null : UiScreen.Path(focused) + " has the focus and is cut off, " + box + " in " + view;
        }

        IEnumerator Taken()
        {
            yield return Asking("keyTraverse");
            yield return Real(0.3f);
            var page = game.Menus.Settings.Controls;
            typeof(ControlsPage).GetMethod("OnHeard", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(page, new object[] { menus.Q<BindingRow>("keyTraverse"), 0, "<Keyboard>/e" });
            yield return Real(0.5f);        // it hears nothing for a moment
        }

        /// <summary>The longest pause card there is.</summary>
        IEnumerator HostPause()
        {
            if (game.Menus.IsOpen) game.Menus.Resume();
            game.Menus.ShowInvite("K7M 2QX", "K7M 2QX");
            yield return Menu(MenuScreen.Pause, 0);
            UiPress.Move(menus, Move.Up);
            Assert.AreEqual("quit", Focused.name);
        }

        IEnumerator HostLeaving()
        {
            UiPlayers.Set(game, true, true);
            yield return HostPause();
            Submit();
            yield return Frames(2);
            UiPlayers.Set(game, false, true);
            Assert.AreEqual("askFirst", Focused.name);
        }

        IEnumerator Wardrobe()
        {
            game.Menus.ShowInvite(null, null);
            yield return Menu(MenuScreen.Pause, 0);
            UiPress.Submit(menus.Q("openBackpack"));
            UiPress.Submit(menus.Q("packClothes"));
            yield return Frames(3);
        }

        /// <summary>With three things on the rack, and most of the collection still to be found.</summary>
        IEnumerator Pack(string page, string group)
        {
            PackStage.Rack(game, 3);
            yield return Menu(MenuScreen.Pause, 0);
            UiPress.Submit(menus.Q("openBackpack"));
            UiPress.Submit(menus.Q(page));
            if (group != null) UiPress.Submit(menus.Q(group));
            game.Menus.Backpack.First.Focus();
            yield return Frames(3);
        }

        IEnumerator Shop(string name, bool sells)
        {
            if (game.Menus.IsOpen) game.Menus.Resume();
            yield return Frames(3);
            game.Menus.ShowShop(ShopCounter.Placed.First(c => c.Shop.name == name));
            if (sells) game.Menus.TurnPage(1);
            yield return Frames(3);
        }

        /// <summary>Every part of the HUD at the same time.</summary>
        IEnumerator Busy(Townsperson who)
        {
            game.Hud.Banner("CART > ROOFTOP > CART!", "4 holds in 6.2 s   New best!");
            game.Hud.Speech(who, "Hey! That is my sandwich, you furry thief!");
            game.Hud.Hint("Drive the cart, pick things up", 3f);
            if (game.Hud.Toasts.Count == 0)
            {
                game.Toast("The town council would like a word.", ToastKind.Warning, 60f);
                game.Toast("Cart delivered to the nearest bit of road.", ToastKind.Info, 60f);
            }
            StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -4f), who.transform.position + Vector3.up * 1.4f, 50f);
            yield return StyleCapture.Wait(0.35f);
        }

        IEnumerator Menu(MenuScreen screen, int page)
        {
            if (game.Menus.IsOpen) game.Menus.Resume();
            yield return Frames(3);
            game.ToggleMenu();
            yield return Frames(3);
            if (screen == MenuScreen.Pause) yield break;
            UiPress.Submit(menus.Q(screen == MenuScreen.Log ? "openLog" : "openSettings"));
            if (screen == MenuScreen.Settings) game.Menus.Settings.Open(page);
            yield return Frames(3);
        }

        IEnumerator Controls(int list)
        {
            yield return Menu(MenuScreen.Settings, 4);
            game.Menus.Settings.Controls.ShowList(list);
            yield return Frames(2);
        }

        IEnumerator Asking(string row)
        {
            yield return Controls(0);
            menus.Q(row).Focus();
            Submit();
            yield return Frames(2);
        }
    }
}
