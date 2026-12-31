using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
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
