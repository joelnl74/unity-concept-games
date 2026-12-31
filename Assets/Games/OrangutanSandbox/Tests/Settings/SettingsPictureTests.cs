using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>Pictures of every state of the settings, for a person to look at.</summary>
    public class SettingsPictureTests
    {
        static readonly Vector2Int[] Sizes = { new(1280, 720), new(1920, 1080), new(1280, 800) };
        SettingsStage stage;

        VisualElement asked;

        ControlsPage Page => stage.Page;

        void Focus(string name)
        {
            asked = stage.Menus.Q(name);
            asked.Focus();
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        IEnumerator Shoot(string name)
        {
            foreach (var size in Sizes)
            {
                PanelShot.Stay(size.x, size.y);
                yield return SettingsStage.Frames(5);
                var scroll = stage.Menus.Q<ScrollView>("settingsScroll");
                var row = Page.IsAsking ? asked : stage.Focused;
                if (row != null && scroll.Contains(row))        // as the menu does when the focus moves
                {
                    scroll.ScrollTo(SettingsScreen.WithHeading(row));
                    scroll.ScrollTo(row);
                }
                yield return new WaitForSecondsRealtime(0.3f);      // colours fade over
                StyleCapture.Shot(name + "_" + size.x + "x" + size.y, size.x, size.y);
            }
            PanelShot.Release();
            yield return SettingsStage.Frames(3);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Settings()
        {
            stage = new SettingsStage();
            yield return stage.Open(true, false, true);
            stage.Game.Cam.Yaw = 90f;
            yield return StyleCapture.Wait(1f);
            stage.Game.ToggleMenu();
            yield return SettingsStage.Frames(3);
            UiPress.Submit(stage.Menus.Q("openSettings"));
            stage.Game.Menus.Settings.Open(1);
            Focus("quality");
            yield return Shoot("set_display");
            stage.Game.Options.TextSize = 150;
            Focus("frameLimit");
            yield return SettingsStage.Frames(4);
            yield return Shoot("set_display_150");
            stage.Game.Options.TextSize = 100;
            stage.Game.Menus.Settings.Open(2);
            Focus("holdUse");
            yield return Shoot("set_access");
            stage.Game.Menus.Settings.Open(3);
            Focus("mouseSpeedX");
            yield return Shoot("set_camera");
            stage.Game.Menus.Settings.Open(4);
            Page.ShowList(0);
            Focus("controlsTab");
            yield return Shoot("set_keys_top");
            Focus("keyTraverse");
            yield return Shoot("set_keys");
            Focus("keySteerRight");
            yield return Shoot("set_keys_cart");
            Focus("keyCancel");
            yield return Shoot("set_keys_end");

            Focus("keyTraverse");
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsListening);
            yield return Shoot("set_waiting");
            yield return stage.Key(Key.E);
            yield return stage.Heard();
            Assert.IsTrue(Page.IsAsking);
            yield return Shoot("set_taken");
            yield return stage.Key(Key.UpArrow, Key.Enter);
            yield return Shoot("set_changed");

            Page.ShowList(1);
            Focus("padTraverse");
            yield return Shoot("set_pad");
            Focus("padUse");
            yield return stage.Press(GamepadButton.South, GamepadButton.West);
            yield return stage.Heard();
            Assert.IsTrue(Page.IsAsking);
            yield return Shoot("set_refused");
            yield return stage.Press(GamepadButton.East);
            Focus("padPause");
            yield return Shoot("set_pad_end");
            Focus("resetBindings");
            yield return stage.Press(GamepadButton.South);
            yield return Shoot("set_reset");
            yield return stage.Press(GamepadButton.East);

            // the prompts at the wheel, with the new keys
            stage.Game.Menus.Resume();
            stage.Game.Ape.SitInCart();
            typeof(SandboxHud).GetField("teaching", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(stage.Game.Hud, null);
            yield return StyleCapture.Wait(1f);
            yield return Shoot("set_hint_cart");
            stage.Game.ToggleMenu();
            yield return SettingsStage.Frames(3);
            UiPress.Submit(stage.Menus.Q("openSettings"));
            stage.Game.Menus.Settings.Open(4);
            Page.ShowList(1);
            stage.Game.Options.TextSize = 150;
            Focus("padInteract");
            yield return SettingsStage.Frames(4);
            yield return Shoot("set_pad_150");
            Page.ShowList(0);
            Focus("keyInteract");
            yield return Shoot("set_keys_150");
            stage.Game.Options.HighContrast = true;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return stage.Key(Key.Enter);
            yield return Shoot("set_waiting_150_contrast");
        }
    }
}
