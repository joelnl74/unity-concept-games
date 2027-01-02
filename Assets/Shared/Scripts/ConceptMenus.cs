using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ConceptGames
{
    /// <summary>Volume, quality, fullscreen and screen-shake settings. Opened from the hub and the pause menu.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        RectTransform layer;
        Action onClose;
        Button qualityButton, fullscreenButton, shakeButton;
        public bool IsOpen => layer != null && layer.gameObject.activeSelf;

        public void Init(Transform canvas)
        {
            layer = UIKit.Layer("Settings", canvas, new Color(0, 0, 0, 0.55f));
            var p = UIKit.Panel("SettingsPanel", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(720, 560), UIKit.PanelSolid);
            UIKit.Label("Title", p, "Settings", 44, UIKit.Gold, new Vector2(40, -26), new Vector2(640, 56), TextAnchor.MiddleLeft, true);
            UIKit.Slider("Master", p, "Master volume", new Vector2(40, -110), 640, ConceptSettings.Master, v => ConceptSettings.Master = v);
            UIKit.Slider("Music", p, "Music", new Vector2(40, -166), 640, ConceptSettings.Music, v => ConceptSettings.Music = v);
            UIKit.Slider("Sfx", p, "Sound effects", new Vector2(40, -222), 640, ConceptSettings.Sfx, v => ConceptSettings.Sfx = v);

            UIKit.Label("QualityLabel", p, "Graphics quality", 22, UIKit.Cream, new Vector2(40, -292), new Vector2(240, 44));
            qualityButton = UIKit.Button("Quality", p, "", new Vector2(330, -290), new Vector2(350, 48), UIKit.ButtonCool, CycleQuality, 22);
            UIKit.Label("FullLabel", p, "Fullscreen", 22, UIKit.Cream, new Vector2(40, -352), new Vector2(240, 44));
            fullscreenButton = UIKit.Button("Fullscreen", p, "", new Vector2(330, -350), new Vector2(350, 48), UIKit.ButtonCool,
                () => { ConceptSettings.Fullscreen = !ConceptSettings.Fullscreen; Refresh(); }, 22);
            UIKit.Label("ShakeLabel", p, "Screen shake", 22, UIKit.Cream, new Vector2(40, -412), new Vector2(240, 44));
            shakeButton = UIKit.Button("Shake", p, "", new Vector2(330, -410), new Vector2(350, 48), UIKit.ButtonCool,
                () => { ConceptSettings.ScreenShake = !ConceptSettings.ScreenShake; Refresh(); }, 22);

            UIKit.Button("Back", p, "Back", new Vector2(230, -480), new Vector2(260, 60), UIKit.ButtonWarm, Close, 26);
            layer.gameObject.SetActive(false);
        }

        void CycleQuality()
        {
            int n = QualitySettings.names.Length;
            if (n == 0) return;
            ConceptSettings.Quality = (ConceptSettings.Quality + 1) % n;
            Refresh();
        }

        void Refresh()
        {
            var names = QualitySettings.names;
            int q = ConceptSettings.Quality;
            UIKit.SetButtonText(qualityButton, names.Length > 0 && q < names.Length ? names[q] + "   (click to change)" : "Default");
            UIKit.SetButtonText(fullscreenButton, ConceptSettings.Fullscreen ? "On" : "Off");
            UIKit.SetButtonText(shakeButton, ConceptSettings.ScreenShake ? "On" : "Off");
        }

        public void Open(Action closed)
        {
            onClose = closed;
            Refresh();
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
        }

        public void Close()
        {
            layer.gameObject.SetActive(false);
            var cb = onClose;
            onClose = null;
            cb?.Invoke();
        }
    }

    /// <summary>Esc menu inside any game: resume, settings, event log, restart, back to hub, quit.</summary>
    public class PauseMenu : MonoBehaviour
    {
        RectTransform layer, logLayer;
        Text title, hint, logText;
        RectTransform panel;
        Button pageButton;
        readonly List<RectTransform> belowPage = new List<RectTransform>();
        IPausePage openPage;
        const float ButtonStep = 74;
        const float PanelHeight = 610;
        public bool IsOpen => openPage != null || (layer != null && layer.gameObject.activeSelf);

        public void Init(Transform canvas)
        {
            layer = UIKit.Layer("Pause", canvas, new Color(0.02f, 0.02f, 0.05f, 0.6f));
            var p = UIKit.Panel("PausePanel", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(520, PanelHeight), UIKit.PanelSolid);
            panel = p;
            title = UIKit.Label("Title", p, "Paused", 44, UIKit.Gold, new Vector2(0, -26), new Vector2(520, 56), TextAnchor.MiddleCenter, true);
            hint = UIKit.Label("Hint", p, "", 18, UIKit.Dim, new Vector2(0, -78), new Vector2(520, 26), TextAnchor.MiddleCenter);
            NameResumeButton(null);
            float y = -118;
            Btn(p, "Resume", ref y, UIKit.ButtonWarm, Resume);
            Btn(p, "Settings", ref y, UIKit.ButtonCool, () => ConceptServices.Settings.Open(null));
            float pageY = y;
            pageButton = Btn(p, "Page", ref pageY, UIKit.ButtonCool, OpenPage);
            pageButton.gameObject.SetActive(false);
            belowPage.Add((RectTransform)Btn(p, "Event log", ref y, UIKit.ButtonCool, ShowLog).transform);
            belowPage.Add((RectTransform)Btn(p, "Restart this game", ref y, UIKit.ButtonCool, () => { ConceptRuntime.ReloadCurrentScene(); }).transform);
            belowPage.Add((RectTransform)Btn(p, "Back to hub", ref y, UIKit.ButtonCool, () => { ConceptRuntime.BackToHub(); }).transform);
            belowPage.Add((RectTransform)Btn(p, "Quit", ref y, new Color(0.45f, 0.2f, 0.18f), ConceptRuntime.Quit).transform);

            logLayer = UIKit.Layer("EventLog", canvas, new Color(0, 0, 0, 0.55f));
            var lp = UIKit.Panel("LogPanel", logLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(860, 640), UIKit.PanelSolid);
            UIKit.Label("LogTitle", lp, "Event log", 40, UIKit.Gold, new Vector2(40, -24), new Vector2(600, 52), TextAnchor.MiddleLeft, true);
            logText = UIKit.Label("LogText", lp, "", 20, UIKit.Cream, new Vector2(40, -90), new Vector2(780, 460), TextAnchor.UpperLeft);
            logText.supportRichText = true;
            UIKit.Button("LogBack", lp, "Back", new Vector2(300, -560), new Vector2(260, 56), UIKit.ButtonWarm,
                () => logLayer.gameObject.SetActive(false), 24);
            logLayer.gameObject.SetActive(false);
            layer.gameObject.SetActive(false);
        }

        /// <summary>What closes this menu on the controller in use. Null for the keyboard.</summary>
        public void NameResumeButton(string button) => hint.text = (button ?? "Esc") + " to resume";

        static Button Btn(Transform p, string label, ref float y, Color c, Action a)
        {
            Button made = UIKit.Button(label, p, label, new Vector2(80, y), new Vector2(360, 62), c, a, 26);
            y -= ButtonStep;
            return made;
        }

        /// <summary>A game that has a page of its own gets a button for it, and the rest moves down.</summary>
        void PlacePageButton()
        {
            string page = (ConceptRuntime.Current as IPausePage)?.PausePageTitle;
            bool hasPage = page != null;
            if (hasPage) UIKit.SetButtonText(pageButton, page);
            if (hasPage == pageButton.gameObject.activeSelf) return;
            pageButton.gameObject.SetActive(hasPage);
            foreach (var below in belowPage) below.anchoredPosition += new Vector2(0, hasPage ? -ButtonStep : ButtonStep);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, PanelHeight + (hasPage ? ButtonStep : 0));
        }

        void OpenPage()
        {
            openPage = (IPausePage)ConceptRuntime.Current;
            layer.gameObject.SetActive(false);
            openPage.ShowPausePage();
        }

        /// <summary>Back from the page of the game to the menu. Does nothing when it is not open.</summary>
        public void ClosePage()
        {
            if (openPage == null) return;
            openPage.HidePausePage();
            openPage = null;
            layer.gameObject.SetActive(true);
        }

        void ShowLog()
        {
            var sb = new StringBuilder();
            var h = ConceptServices.Toasts.History;
            int from = Mathf.Max(0, h.Count - 18);
            for (int i = h.Count - 1; i >= from; i--)
            {
                var e = h[i];
                string hex = ColorUtility.ToHtmlStringRGB(ToastFeed.ColourOf(e.Kind));
                sb.Append("<color=#").Append(hex).Append(">").Append(FormatTime(e.Time)).Append("</color>   ").Append(e.Text).Append('\n');
            }
            logText.text = sb.Length > 0 ? sb.ToString() : "Nothing has happened yet.";
            logLayer.gameObject.SetActive(true);
            logLayer.SetAsLastSibling();
        }

        static string FormatTime(float t)
        {
            int s = Mathf.FloorToInt(t);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        public void Open()
        {
            if (ConceptRuntime.Current == null) return;
            title.text = "Paused - " + ConceptRuntime.Current.Title;
            PlacePageButton();
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
            ConceptRuntime.SetPaused(true);
        }

        public void Resume()
        {
            ClosePage();
            layer.gameObject.SetActive(false);
            logLayer.gameObject.SetActive(false);
            if (ConceptServices.Settings.IsOpen) ConceptServices.Settings.Close();
            ConceptRuntime.SetPaused(false);
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                // Esc closes the topmost sub-panel first
                if (openPage != null) { ClosePage(); return; }
                if (ConceptServices.Settings.IsOpen) { ConceptServices.Settings.Close(); return; }
                if (logLayer.gameObject.activeSelf) { logLayer.gameObject.SetActive(false); return; }
                Resume();
            }
            else Open();
        }

        public void ForceClose()
        {
            // The scene is gone, and its page with it
            openPage = null;
            if (layer != null) layer.gameObject.SetActive(false);
            if (logLayer != null) logLayer.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// F3 (or the backquote key) toggles a debug panel: FPS, time scale, the game's own status text and
    /// one button per <see cref="DebugCommand"/> the current game exposes.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        RectTransform panel, commandArea, togglePanel;
        Text statusText;
        static readonly Color SwitchOn = new Color(0.2f, 0.46f, 0.3f), SwitchOff = new Color(0.32f, 0.17f, 0.16f);
        IConceptGame builtFor;
        float fps, fpsTimer;
        int frames;
        static readonly float[] Scales = { 0.25f, 1f, 2f, 4f, 8f };
        public bool IsOpen => panel != null && panel.gameObject.activeSelf;

        public void Init(Transform canvas)
        {
            panel = UIKit.Panel("Debug", canvas, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0),
                new Vector2(430, 760), new Color(0.03f, 0.05f, 0.06f, 0.93f));
            UIKit.Label("Title", panel, "DEBUG  (F3)", 24, new Color(0.5f, 1f, 0.7f), new Vector2(18, -10), new Vector2(390, 36), TextAnchor.MiddleLeft, true);
            statusText = UIKit.Label("Status", panel, "", 17, UIKit.Cream, new Vector2(18, -50), new Vector2(394, 230), TextAnchor.UpperLeft);
            UIKit.Label("SpeedLabel", panel, "Time scale", 18, UIKit.Dim, new Vector2(18, -288), new Vector2(200, 28));
            for (int i = 0; i < Scales.Length; i++)
            {
                float s = Scales[i];
                UIKit.Button("Speed" + s, panel, "x" + s, new Vector2(18 + i * 79, -318), new Vector2(72, 38),
                    UIKit.ButtonCool, () => ConceptRuntime.SetDebugTimeScale(s), 18);
            }
            commandArea = new GameObject("Commands", typeof(RectTransform)).GetComponent<RectTransform>();
            commandArea.SetParent(panel, false);
            UIKit.Place(commandArea, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -370), new Vector2(430, 390));
            panel.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            panel.gameObject.SetActive(!panel.gameObject.activeSelf);
            if (panel.gameObject.activeSelf) panel.SetAsLastSibling();
        }

        void RebuildToggles()
        {
            if (togglePanel != null) Destroy(togglePanel.gameObject);
            togglePanel = null;
            if (!(builtFor is IDebugToggles source)) return;
            var rows = source.DebugToggles;
            togglePanel = UIKit.Box("Toggles", panel, new Vector2(442, 0), new Vector2(516, 70 + rows.Count * 48), new Color(0.03f, 0.05f, 0.06f, 0.93f));
            UIKit.Label("Title", togglePanel, source.DebugTogglesTitle, 22, new Color(0.5f, 1f, 0.7f), new Vector2(18, -10), new Vector2(480, 36), TextAnchor.MiddleLeft, true);
            var refresh = new List<System.Action>();
            void Refresh() { foreach (var r in refresh) r(); }
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                float y = -56 - i * 48;
                UIKit.Button("Row_" + row.Label, togglePanel, row.Label, new Vector2(18, y), new Vector2(156, 42), UIKit.ButtonCool, () =>
                {
                    bool any = false;
                    foreach (var t in row.Toggles) any |= t.Get();
                    foreach (var t in row.Toggles) t.Set(!any);
                    Refresh();
                }, 17);
                for (int k = 0; k < row.Toggles.Length; k++)
                {
                    var t = row.Toggles[k];
                    var b = UIKit.Button("Toggle_" + row.Label + "_" + t.Label, togglePanel, "", new Vector2(182 + k * 108, y), new Vector2(102, 42), SwitchOn,
                        () => { t.Set(!t.Get()); Refresh(); }, 16);
                    refresh.Add(() =>
                    {
                        UIKit.SetButtonText(b, t.Label + (t.Get() ? " on" : " off"));
                        b.GetComponent<Image>().color = t.Get() ? SwitchOn : SwitchOff;
                    });
                }
            }
            Refresh();
        }

        void RebuildCommands()
        {
            builtFor = ConceptRuntime.Current;
            for (int i = commandArea.childCount - 1; i >= 0; i--) Destroy(commandArea.GetChild(i).gameObject);
            RebuildToggles();
            var cmds = builtFor?.DebugCommands;
            if (cmds == null) return;
            for (int i = 0; i < cmds.Count; i++)
            {
                var c = cmds[i];
                int col = i % 2, row = i / 2;
                UIKit.Button("Cmd", commandArea, c.Label, new Vector2(18 + col * 200, -row * 48), new Vector2(192, 42),
                    new Color(0.18f, 0.3f, 0.26f), () =>
                    {
                        c.Run();
                        ConceptServices.Toasts.Show("Debug: " + c.Label, ToastKind.Info, 1.5f);
                    }, 17);
            }
        }

        void Update()
        {
            frames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f) { fps = frames / fpsTimer; frames = 0; fpsTimer = 0f; }
            if (!IsOpen) return;
            if (builtFor != ConceptRuntime.Current) RebuildCommands();

            var sb = new StringBuilder();
            sb.Append("FPS ").Append(Mathf.RoundToInt(fps)).Append("   time x").Append(Time.timeScale.ToString("0.##"));
            sb.Append("   ").Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name).Append('\n');
            if (ConceptRuntime.Current != null)
            {
                sb.Append('\n').Append(ConceptRuntime.Current.DebugStatus());
            }
            else sb.Append("\n(no game running - this is the hub)");
            statusText.text = sb.ToString();
        }
    }
}
