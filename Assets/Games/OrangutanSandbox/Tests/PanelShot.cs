using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// UI Toolkit panels are drawn on the screen and not by a camera, so a picture of a camera has no HUD. While pictures are
    /// wanted, panels and camera keep the size of the picture all the time and the normal player loop lays them out; the
    /// picture then shows the HUD as it was at the end of the last frame. Forcing layout and paint inside one frame does not
    /// work: the paint keeps the old vertices.
    /// </summary>
    public static class PanelShot
    {
        static readonly System.Type Runtime = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static RenderTexture window;

        static void Call(string method) => Runtime.GetMethod(method, Any, null, System.Type.EmptyTypes, null).Invoke(null, null);
        static void Apply(PanelSettings s) => typeof(PanelSettings).GetMethod("ApplyPanelSettings", Any).Invoke(s, null);

        static List<PanelSettings> Panels()
        {
            var all = new List<PanelSettings>();
            foreach (var d in Object.FindObjectsByType<UIDocument>())
                if (d.panelSettings != null && d.rootVisualElement != null && !all.Contains(d.panelSettings)) all.Add(d.panelSettings);
            all.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
            return all;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Watch()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (StyleCapture.Active) SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Stay(StyleCapture.Width, StyleCapture.Height);

        /// <summary>From now on the game behaves as in a window of this size. Give it two frames before a picture.</summary>
        public static void Stay(int width, int height)
        {
            var game = SandboxGame.Instance;
            if (game == null) return;
            var old = window;
            window = new RenderTexture(width, height, 24);
            game.Cam.Cam.aspect = (float)width / height;
            foreach (var p in Panels()) p.targetTexture = window;
            if (old != null) old.Release();
        }

        /// <summary>Back to the real window.</summary>
        public static void Release()
        {
            foreach (var p in Panels()) { p.targetTexture = null; Apply(p); }
            if (SandboxGame.Instance != null) SandboxGame.Instance.Cam.Cam.ResetAspect();
            if (window != null) window.Release();
            window = null;
        }

        /// <summary>Draws every panel over what is already in the texture.</summary>
        public static void DrawOver(RenderTexture target)
        {
            var panels = Panels();
            if (panels.Count == 0) return;
            if (window == null || window.width != target.width || window.height != target.height) throw new System.InvalidOperationException("Call PanelShot.Stay(" + target.width + ", " + target.height + ") two frames before this picture.");
            foreach (var p in panels) { p.targetTexture = target; Apply(p); }
            Call("RenderOffscreenPanels");
            foreach (var p in panels) { p.targetTexture = window; Apply(p); }
        }
    }
}
