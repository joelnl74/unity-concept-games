using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// Every page of the first screen in several windows: nothing sticks out, no text is too small, and the buttons are large enough
    /// (UX guide 11, 13 and 15). With OSB_SHOTS set to a folder it also saves pictures. The code in them is made up.
    /// </summary>
    public sealed class PrivateGamePictureTests : CoopTownFixture
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float SmallestText = 26f, SmallestButton = 48f;      // pixels in a window 1080 high
        private const float SafeEdge = 0.02f;
        private static readonly System.Type Runtime = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
        private static readonly (int width, int height)[] Windows = { (1280, 720), (1920, 1080), (1280, 800), (2560, 1080) };

        private readonly List<string> problems = new List<string>();

        private static string Folder => System.Environment.GetEnvironmentVariable("OSB_SHOTS");

        // the first screen, or the menus once the town is there
        private UIDocument Page => (Town != null ? (Component)Town.Menus : panel).GetComponent<UIDocument>();

        [UnityTest]
        public IEnumerator EveryPageFitsAndCanBeRead()
        {
            problems.Clear();
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            var games = new FakeGames(FreePort.GiveTo(panel));
            panel.Use(null);
            yield return Shot("start_not_set_up");
            panel.Use(games);
            yield return Shot("start");
            Click("openJoin");
            yield return Shot("join");
            panel.EnterCode(FakeGames.Code);
            yield return Shot("join_ready");
            foreach (var problem in new[] { PrivateGameProblem.WrongCode, PrivateGameProblem.Full, PrivateGameProblem.OtherVersion, PrivateGameProblem.NoInternet, PrivateGameProblem.NoAnswer })
            {
                games.Failure = new PrivateGameException(problem);
                Click("join");
                yield return WaitFor(() => panel.IsIdle);
                yield return Shot("error_" + problem);
            }
            ConceptGames.ConceptClipboard.Text = PlaytestInvite.Format("editor", "elsewhere", FakeGames.Code);
            Click("paste");
            yield return Shot("error_OtherEnvironment");
            Click("joinBack");
            games.TakesForever = true;
            Click("host");
            yield return Shot("opening");
            Click("leave");
            yield return WaitFor(() => panel.IsIdle);
            games.TakesForever = false;
            Click("host");
            yield return WaitFor(() => panel.InviteText != null && !panel.IsIdle);
            yield return Shot("host");
            Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));
        }

        [UnityTest]
        public IEnumerator ThePauseMenuHasRoomForTheCode()
        {
            problems.Clear();
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            panel.Use(new FakeGames(FreePort.GiveTo(panel)));
            Click("host");
            yield return WaitFor(() => panel.InviteText != null && !panel.IsIdle);
            Click("start");
            yield return WaitFor(() => Town != null && !Town.IsWaiting, 90f);
            Town.Menus.Open();
            yield return Shot("pause");
            Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));
        }

        private IEnumerator Shot(string name)
        {
            foreach (var (width, height) in Windows)
            {
                var settings = Page.panelSettings;
                var target = new RenderTexture(width, height, 24);
                settings.targetTexture = target;
                yield return new WaitForSecondsRealtime(0.25f);      // colours and the size of what has the focus change over a moment
                yield return null;
                Check(name + " " + width + "x" + height);
                if (!string.IsNullOrEmpty(Folder) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                    cam.targetTexture = target;
                    cam.Render();
                    cam.targetTexture = null;
                    Apply(settings);
                    Runtime.GetMethod("RenderOffscreenPanels", Any, null, System.Type.EmptyTypes, null).Invoke(null, null);
                    Save(target, name + "_" + width + "x" + height);
                }
                settings.targetTexture = null;
                Apply(settings);
                yield return null;
                target.Release();
            }
        }

        private static void Apply(PanelSettings settings) => typeof(PanelSettings).GetMethod("ApplyPanelSettings", Any).Invoke(settings, null);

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

        private void Check(string where)
        {
            var root = Page.rootVisualElement;
            var window = root.panel.visualTree.worldBound;
            float pixels = 1080f / window.height;     // of a 1080 high window for one unit of the panel
            var safe = new Rect(window.x + window.width * SafeEdge, window.y + window.height * SafeEdge, window.width * (1f - 2f * SafeEdge), window.height * (1f - 2f * SafeEdge));
            root.Query<TextElement>().ForEach(text =>
            {
                if (string.IsNullOrEmpty(text.text) || !IsShown(text))
                {
                    return;
                }
                var box = text.worldBound;
                string what = where + ": \"" + text.text + "\" ";
                if (box.xMin < safe.xMin || box.yMin < safe.yMin || box.xMax > safe.xMax || box.yMax > safe.yMax)
                {
                    problems.Add(what + "sticks out: " + box);
                }
                if (text.resolvedStyle.fontSize * pixels < SmallestText)
                {
                    problems.Add(what + "is " + text.resolvedStyle.fontSize * pixels + " px");
                }
                if (text is Button && box.height * pixels < SmallestButton)
                {
                    problems.Add(what + "is only " + box.height * pixels + " px high");
                }
                var need = text.MeasureTextSize(text.text, text.contentRect.width + 2f, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                if (need.y > text.contentRect.height + 3f || need.x > text.contentRect.width + 3f)
                {
                    problems.Add(what + "needs " + need + " and has " + text.contentRect.size);
                }
            });
        }

        private static bool IsShown(VisualElement e)
        {
            for (; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
