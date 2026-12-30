using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ConceptGames.Tests
{
    /// <summary>What every test here needs: made-up devices, a scene with a fixed clock, and the player's settings left as they were.</summary>
    public abstract class Stage
    {
        private static readonly string[] Keys = { "concept.master", "concept.music", "concept.sfx" };
        private readonly Dictionary<string, float> saved = new();
        private float master, music, sfx;
        private bool shake;

        protected Hands Hands { get; private set; }

        [UnitySetUp]
        public IEnumerator Begin()
        {
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    saved[key] = PlayerPrefs.GetFloat(key);
                }
            }
            shake = ConceptSettings.ScreenShake;
            master = ConceptSettings.Master;
            music = ConceptSettings.Music;
            sfx = ConceptSettings.Sfx;
            Hands = new Hands();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            Hands.Dispose();
            Time.captureFramerate = 0;
            if (ConceptServices.Debug.IsOpen)
            {
                ConceptServices.Debug.Toggle();
            }
            ConceptServices.Settings.Close();
            ConceptServices.Pause.Resume();
            ConceptRuntime.SetPaused(false);
            ConceptSettings.ScreenShake = shake;
            ConceptSettings.Master = master;
            ConceptSettings.Music = music;
            ConceptSettings.Sfx = sfx;
            foreach (string key in Keys)
            {
                PlayerPrefs.DeleteKey(key);
                if (saved.TryGetValue(key, out float value))
                {
                    PlayerPrefs.SetFloat(key, value);
                }
            }
            PlayerPrefs.Save();
            yield return null;
        }

        protected static IEnumerator Open(string scene)
        {
            Random.InitState(7);
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return Hands.Frames(5);
        }

        protected static IEnumerator Frames(int count) => Hands.Frames(count);

        /// <summary>The document of the scene, not the shared one.</summary>
        protected static VisualElement Ui() => Object.FindObjectsByType<UIDocument>().First(d => d.GetComponent<ConceptServices>() == null).rootVisualElement;

        protected static VisualElement SharedUi() => ConceptServices.Ensure().GetComponent<UIDocument>().rootVisualElement;

        protected static VisualElement Focused(VisualElement root) => root.panel.focusController.focusedElement as VisualElement;

        protected static bool IsShown(VisualElement e)
        {
            for (; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden
                    || e.resolvedStyle.opacity <= 0f)
                {
                    return false;
                }
            }
            return true;
        }

        protected static T Private<T>(object from, string field) =>
            (T)from.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(from);

        protected static void Run(string command) => ConceptRuntime.Current.DebugCommands.First(c => c.Label == command).Run();

        protected static List<VisualElement> ItemsOf(VisualElement screen) =>
            screen.Query(className: MenuFocus.ItemClass).ToList().Where(e => IsShown(e) && e.enabledInHierarchy).ToList();

        /// <summary>From every item in every direction: the focus stays on an item of this screen, and every item can be reached.</summary>
        protected IEnumerator CheckNoDeadEnds(VisualElement screen)
        {
            var pad = new[]
            {
                UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown, UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp,
                UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight, UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft
            };
            var items = ItemsOf(screen);
            var seen = new HashSet<VisualElement> { Focused(screen) };
            Assert.Contains(Focused(screen), items, screen.name + " opened without a focus");
            var open = new Queue<VisualElement>(seen);
            while (open.Count > 0)
            {
                var from = open.Dequeue();
                foreach (var button in pad)
                {
                    from.Focus();
                    yield return Hands.Tap(button);
                    var to = Focused(screen);
                    Assert.Contains(to, items, screen.name + ": lost the focus from " + from.name + " with " + button);
                    if (seen.Add(to))
                    {
                        open.Enqueue(to);
                    }
                }
            }
            CollectionAssert.AreEquivalent(items, seen, screen.name + ": some items cannot be reached");
        }
    }
}
