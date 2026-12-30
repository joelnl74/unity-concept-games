using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CleanTheFlue;
using CleanTheFlue.Rooftops;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ConceptGames.Tests
{
    /// <summary>
    /// Every screen in four windows: checks that nothing sticks out and that no text is too small. With OSB_SHOTS set to a
    /// folder it also saves pictures. The panels draw into a texture of the size of the window; the normal player loop lays
    /// them out, which takes two frames.
    /// </summary>
    public class PictureTests : Stage
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float SmallestText = 26f;
        private static readonly System.Type Runtime = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
        private static readonly (string suffix, int width, int height)[] Windows =
        {
            ("", 1672, 941), ("_narrow", 1024, 768), ("_720", 1280, 720), ("_wide", 2560, 1080)
        };

        private static string Folder => System.Environment.GetEnvironmentVariable("OSB_SHOTS");

        private readonly List<string> problems = new();

        private static List<PanelSettings> Panels() => Object.FindObjectsByType<UIDocument>()
            .Where(d => d.panelSettings != null && d.rootVisualElement != null).Select(d => d.panelSettings).Distinct().OrderBy(p => p.sortingOrder).ToList();

        private static void Apply(PanelSettings panel) => typeof(PanelSettings).GetMethod("ApplyPanelSettings", Any).Invoke(panel, null);

        /// <summary>The game may have changed a text or shown a label in this very frame. Unity gives it its size later in the frame, after the tests have run.</summary>
        private static void LayOut()
        {
            foreach (var panel in new[] { Ui().panel, SharedUi().panel }.Distinct())
            {
                panel.GetType().GetMethod("ValidateLayout", Any).Invoke(panel, null);
            }
        }

        [SetUp]
        public void Forget() => problems.Clear();

        private IEnumerator Shot(string name)
        {
            foreach (var (suffix, width, height) in Windows)
            {
                var target = new RenderTexture(width, height, 24);
                var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                cam.aspect = (float)width / height;
                Panels().ForEach(p => p.targetTexture = target);
                yield return Frames(4);
                LayOut();
                Check(name + suffix);
                if (!string.IsNullOrEmpty(Folder) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    cam.targetTexture = target;
                    cam.Render();
                    cam.targetTexture = null;
                    Panels().ForEach(Apply);
                    Runtime.GetMethod("RenderOffscreenPanels", Any, null, System.Type.EmptyTypes, null).Invoke(null, null);
                    Save(target, name + suffix);
                }
                Panels().ForEach(p => { p.targetTexture = null; Apply(p); });
                cam.ResetAspect();
                yield return null;
                target.Release();
            }
        }

        private static void Save(RenderTexture target, string name)
        {
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), picture.EncodeToPNG());
            Object.Destroy(picture);
        }

        private void Check(string name)
        {
            foreach (var root in new[] { Ui(), SharedUi() })
            {
                var debug = root.Q("debug");
                var window = root.panel.visualTree.worldBound;
                window = new Rect(window.x - 1f, window.y - 1f, window.width + 2f, window.height + 2f);
                root.Query<TextElement>().ForEach(label =>
                {
                    if (string.IsNullOrEmpty(label.text) || !IsShown(label) || label.resolvedStyle.opacity <= 0f || debug != null && debug.Contains(label)
                        || label.GetFirstAncestorOfType<ScrollView>() != null || label.ClassListContains("cg-float"))
                    {
                        return;
                    }
                    var box = label.worldBound;
                    string what = name + ": \"" + label.text + "\" ";
                    if (box.xMin < window.xMin || box.yMin < window.yMin || box.xMax > window.xMax || box.yMax > window.yMax)
                    {
                        problems.Add(what + "sticks out of the window: " + box);
                    }
                    if (label.resolvedStyle.fontSize < SmallestText && !label.ClassListContains("chimney__machine"))
                    {
                        problems.Add(what + "is " + label.resolvedStyle.fontSize + " px");
                    }
                    var need = label.MeasureTextSize(label.text, label.contentRect.width + 2f, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                    if (need.y > label.contentRect.height + 3f || need.x > label.contentRect.width + 3f)
                    {
                        problems.Add(what + "needs " + need + " and has " + label.contentRect.size);
                    }
                });
            }
        }

        private void Report() => Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));

        private IEnumerator Menus(string game)
        {
            ConceptServices.Pause.Open();
            yield return Frames(3);
            yield return Shot(game + "_pause");
            SharedUi().Q("openSettings").Focus();
            yield return Hands.Tap(UnityEngine.InputSystem.Key.Enter);
            yield return Shot(game + "_settings");
            ConceptServices.Settings.Close();
            SharedUi().Q("openLog").Focus();
            yield return Hands.Tap(UnityEngine.InputSystem.Key.Enter);
            yield return Shot(game + "_log");
            ConceptServices.Pause.Resume();
            ConceptServices.Debug.Toggle();
            yield return Frames(5);
            yield return Shot(game + "_debug");
            ConceptServices.Debug.Toggle();
        }

        [UnityTest]
        public IEnumerator Hub()
        {
            yield return Open("Hub");
            yield return Shot("hub");
            yield return Hands.Tap(UnityEngine.InputSystem.Key.DownArrow);
            yield return Shot("hub_rooftops");
            ConceptServices.Settings.Open(null);
            yield return Frames(3);
            yield return Shot("hub_settings");
            ConceptServices.Settings.Close();
            ConceptServices.Debug.Toggle();
            yield return Frames(5);
            yield return Shot("hub_debug");
            ConceptServices.Debug.Toggle();
            Hands.PlugIn();
            yield return Hands.Tap(GamepadButton.DpadDown);
            yield return Shot("hub_pad");
            Report();
        }

        [UnityTest]
        public IEnumerator Flue()
        {
            yield return Open("CleanTheFlue");
            var g = Object.FindAnyObjectByType<GameBootstrap>();
            yield return Shot("flue_title");
            g.StartGame();
            yield return Frames(200);
            yield return Shot("flue_play");
            yield return Frames(200);
            Run("+100 coins");
            Run("Fill sack");
            g.BuyUpgrade(UpgradeId.Bristles);
            g.BuyUpgrade(UpgradeId.Rotary);
            Run("Reveal ring");
            yield return Frames(40);
            yield return Shot("flue_toasts");
            g.UI.ToggleHelp();
            yield return Frames(250);
            yield return Shot("flue_help");
            g.UI.ToggleHelp();
            g.Talents.Open();
            yield return Frames(3);
            yield return Shot("flue_talents");
            g.Talents.Close();
            yield return Menus("flue");
            Hands.PlugIn();
            yield return Hands.Tap(GamepadButton.DpadLeft);
            yield return Shot("flue_pad");
            Run("+1000 coins");
            Run("Win now");
            yield return Frames(10);
            g.CollectRing();
            yield return Frames(260);
            yield return Shot("flue_win");
            Report();
        }

        [UnityTest]
        public IEnumerator Rooftops()
        {
            yield return Open("Rooftops");
            var g = RooftopsGame.Instance;
            yield return Shot("roof_title");
            g.StartGame();
            yield return Frames(60);
            yield return Shot("roof_play");
            Run("+100 coins");
            Run("Fill sack");
            yield return Frames(30);
            g.UI.SetShop(true);
            yield return Frames(3);
            yield return Shot("roof_shop");
            g.UI.SetShop(false);
            yield return Frames(300);
            Run("+5000 coins");
            Run("Max all upgrades");
            Run("Teleport to roof");
            yield return Frames(60);
            yield return Shot("roof_toasts");
            Run("Install machine here (nearest)");
            Run("Auto-route nearest line");
            yield return Frames(400);
            g.Tool.ToggleBuild();
            yield return Frames(10);
            yield return Shot("roof_build");
            g.Tool.ExitBuild();
            yield return Menus("roof");
            Hands.PlugIn();
            yield return Hands.Tap(GamepadButton.DpadLeft);
            yield return Shot("roof_pad");
            Run("Win now");
            yield return Frames(400);
            yield return Shot("roof_win");
            Report();
        }
    }
}
