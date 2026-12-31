using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>One picture of every HUD and menu state, for looking at. Does nothing without OSB_SHOTS.</summary>
    public class UiPictureTests
    {
        SandboxGame game;
        VisualElement menus;

        [TearDown]
        public void Restore()
        {
            PanelShot.Release();
            Time.captureFramerate = 0;
            ConceptRuntime.SetPaused(false);
        }

        IEnumerator Load()
        {
            if (!StyleCapture.Active) Assert.Ignore("OSB_SHOTS is not set");
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Options.StopSaving();
            game.Options.Reset();
            menus = game.Menus.GetComponent<UIDocument>().rootVisualElement;
        }

        /// <summary>A picture for a window of another size.</summary>
        static IEnumerator At(string name, int width, int height)
        {
            PanelShot.Stay(width, height);
            yield return Settle();
            StyleCapture.Shot(name, width, height);
            PanelShot.Stay(StyleCapture.Width, StyleCapture.Height);
            yield return Settle();
        }

        static IEnumerator Settle() { for (float end = Time.realtimeSinceStartup + 0.3f; Time.realtimeSinceStartup < end;) yield return null; }

        [UnityTest]
        public IEnumerator Hud()
        {
            yield return Load();
            var ape = game.Ape;
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("ui_prompt_grab");
            yield return At("ui_prompt_1280x800", 1280, 800);
            yield return At("ui_prompt_3840x2160", 3840, 2160);
            yield return At("ui_prompt_2560x1080", 2560, 1080);
            game.Options.TextSize = 150;
            yield return null;
            yield return At("ui_prompt_150", 1920, 1080);
            yield return At("ui_prompt_150_1280x800", 1280, 800);
            game.Options.HighContrast = true;
            yield return null;
            yield return At("ui_prompt_150_contrast", 1920, 1080);
            game.Options.Reset();

            ape.Teleport(game.Cart.transform.position + new Vector3(1.6f, 0.3f, 0f));
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            yield return StyleCapture.Wait(1f);
            StyleCapture.Shot("ui_prompt_drive");
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            for (float end = Time.time + 3f; ape.State != ApeState.Cart && Time.time < end;) yield return null;
            for (float end = Time.time + 3f; Time.time < end;) { game.Cart.Drive(1f, 0f, false); yield return null; }
            StyleCapture.Shot("ui_driving");

            game.Hud.Banner("CART > ROOFTOP > CART!", "4 holds in 6.2 s   New best!");
            game.Toast("Smooth landing.", ToastKind.Good, 5f);
            yield return StyleCapture.Wait(0.5f);
            StyleCapture.Shot("ui_banner");
            var who = game.Level.People[0];
            ape.Teleport(who.transform.position + new Vector3(-2.2f, 0.4f, 1f));
            game.Toast("The town council would like a word.", ToastKind.Warning, 5f);
            StyleCapture.Frame(who.transform.position + new Vector3(2.5f, 1.8f, -5f), who.transform.position + Vector3.up * 1.4f, 50f);
            game.Hud.Speech(who, "Hey! That is my sandwich, you furry thief!");
            yield return StyleCapture.Wait(0.5f);
            StyleCapture.Shot("ui_speech");
        }

        /// <summary>What only shows up with a controller in the hands, in the windows of the playtest and with the largest text.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator MenusWithAController()
        {
            if (!StyleCapture.Active) Assert.Ignore("OSB_SHOTS is not set");
            var stage = new SettingsStage();
            yield return stage.Open(true, false, true);
            game = stage.Game;
            menus = stage.Menus;
            game.Cam.Yaw = 90f;
            yield return StyleCapture.Wait(1f);

            yield return stage.Press(GamepadButton.Start);
            yield return Everywhere("pad_pause", 5);
            yield return stage.Press(GamepadButton.DpadUp, GamepadButton.South);
            yield return Everywhere("pad_quit", 5);
            yield return stage.Press(GamepadButton.East, GamepadButton.East);

            UiPlayers.Set(game, true, true);
            game.Menus.ShowInvite("K7M 2QX", "K7M 2QX");
            yield return stage.Press(GamepadButton.Start, GamepadButton.DpadUp);
            yield return Everywhere("pad_host", 10);
            yield return stage.Press(GamepadButton.South);
            yield return Everywhere("pad_host_quit", 10);
            yield return stage.Press(GamepadButton.East, GamepadButton.East);
            UiPlayers.Set(game, false, true);
            game.Menus.ShowInvite(null, null);

            yield return stage.Press(GamepadButton.Start, GamepadButton.DpadDown, GamepadButton.South, GamepadButton.LeftShoulder);
            stage.Row("padUse").Focus();
            game.Options.TextSize = 150;
            yield return stage.Press(GamepadButton.South);
            yield return At("pad_listening_150_1280x800", 1280, 800);
            game.Options.TextSize = 100;
            yield return At("pad_listening_1920x1080", 1920, 1080);
            yield return stage.Press(GamepadButton.West);
            yield return stage.Heard();
            yield return Everywhere("pad_refused", 5);
            yield return stage.Press(GamepadButton.East);
            stage.Row("padDrop").Focus();
            yield return stage.Press(GamepadButton.South, GamepadButton.South);
            yield return stage.Heard();
            yield return Everywhere("pad_taken", 5);
            yield return stage.Press(GamepadButton.East, GamepadButton.East, GamepadButton.East);

            foreach (string name in new[] { "Outfitter", "Market" })
            {
                game.Menus.ShowShop(ShopCounter.Placed.First(c => c.Shop.name == name));
                yield return Everywhere("pad_shop_" + name, 5);
                game.Options.ScreenEdge = 10;
                yield return Everywhere("pad_shop_" + name + "_edge", 10);
                game.Menus.Resume();
            }
            yield return stage.Press(GamepadButton.Start);
            foreach (string page in new[] { "Items", "Clothes", "Collection" })
            {
                game.Menus.Open();
                UiPress.Submit(menus.Q("openBackpack"));
                UiPress.Submit(menus.Q("pack" + page));
                yield return Everywhere("pad_pack_" + page, 5);
                game.Menus.Resume();
            }
            game.Menus.Resume();

            yield return stage.Press(GamepadButton.DpadLeft);
            UnityEngine.InputSystem.InputSystem.RemoveDevice(stage.Pad);
            yield return SettingsStage.Frames(3);
            yield return Everywhere("pad_unplugged", 5);
            yield return stage.Close();
        }

        IEnumerator Everywhere(string name, int edge)
        {
            game.Options.ScreenEdge = edge;
            foreach (int text in new[] { 100, 150 })
            {
                game.Options.TextSize = text;
                yield return At(name + "_" + text + "_1280x800", 1280, 800);
                yield return At(name + "_" + text + "_1920x1080", 1920, 1080);
            }
            game.Options.TextSize = 100;
            game.Options.ScreenEdge = SandboxOptions.DefaultEdge;
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Menus()
        {
            yield return Load();
            var keys = game.Hud.GetComponent<ActionLabels>();
            game.Hud.Labels = game.Menus.Labels = keys;
            game.Cam.Yaw = 90f;
            yield return StyleCapture.Wait(1f);
            game.Toast("Smooth landing.", ToastKind.Good, 1f);
            game.Toast("The town council would like a word.", ToastKind.Warning, 1f);
            game.Toast("Cart delivered to the nearest bit of road.", ToastKind.Info, 1f);
            game.ToggleMenu();
            yield return Settle();
            yield return Settle();
            StyleCapture.Shot("ui_pause");
            UiPress.Move(menus, NavigationMoveEvent.Direction.Down);
            yield return Settle();
            StyleCapture.Shot("ui_pause_second");
            UiPress.Submit(UiPress.Focused(menus));
            UiPress.Move(menus, NavigationMoveEvent.Direction.Down);
            yield return Settle();
            StyleCapture.Shot("ui_settings_sound");
            string[] names = { "display", "access", "camera", "controls" };
            for (int i = 0; i < names.Length; i++)
            {
                UiPress.Move(menus, NavigationMoveEvent.Direction.Next);
                if (i < 3) UiPress.Move(menus, NavigationMoveEvent.Direction.Down);
                if (i == 3) keys.Use(PromptDevice.PlayStation);
                yield return Settle();
                StyleCapture.Shot("ui_settings_" + names[i]);
            }
            keys.Use(PromptDevice.Xbox);
            game.Options.TextSize = 150;
            game.Menus.TurnPage(2);         // from the last page over the first to the second
            yield return Settle();
            yield return At("ui_settings_150_1280x800", 1280, 800);
            yield return At("ui_settings_150_1920x1080", 1920, 1080);
            yield return At("ui_settings_150_2560x1080", 2560, 1080);
            game.Options.TextSize = 100;
            game.Options.HighContrast = true;
            yield return Settle();
            StyleCapture.Shot("ui_settings_contrast");
            yield return At("ui_settings_3840x2160", 3840, 2160);
            game.Options.HighContrast = false;
            game.Menus.Back();
            yield return Settle();
            UiPress.Submit(menus.Q("openLog"));
            yield return Settle();
            StyleCapture.Shot("ui_log");
            game.Menus.Resume();
            game.ToggleDebug();
            yield return Settle();
            StyleCapture.Shot("ui_debug");
            game.ToggleDebug();

            // the safe area, drawn: everything of the HUD stays inside the lines
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.left = line.style.right = line.style.top = line.style.bottom = 0f;
            line.style.borderLeftWidth = line.style.borderRightWidth = line.style.borderTopWidth = line.style.borderBottomWidth = 3f;
            line.style.borderLeftColor = line.style.borderRightColor = line.style.borderTopColor = line.style.borderBottomColor = Color.magenta;
            game.Hud.GetComponent<UIDocument>().rootVisualElement.Q("safe").Add(line);
            yield return StyleCapture.Wait(0.5f);
            yield return At("ui_safe_area", 1920, 1080);
        }
    }
}
