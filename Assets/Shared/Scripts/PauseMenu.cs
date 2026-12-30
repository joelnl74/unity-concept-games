using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>Esc menu inside any game: resume, settings, event log, restart, back to hub, quit.</summary>
    public sealed class PauseMenu
    {
        private const int LogLines = 18;

        private readonly VisualElement card;
        private readonly Label subtitle;
        private readonly ScrollView logLines;
        private readonly VisualTreeAsset logLine;
        private readonly MenuFocus menu, log;
        private readonly SettingsPanel settings;
        private readonly ToastFeed toasts;
        private readonly Button resume;

        public PauseMenu(VisualElement screen, VisualElement logScreen, VisualTreeAsset logLine, SettingsPanel settings, ToastFeed toasts, Action back)
        {
            this.logLine = logLine;
            this.settings = settings;
            this.toasts = toasts;
            card = screen.Q("pauseCard");
            subtitle = screen.Q<Label>("pauseGame");
            logLines = logScreen.Q<ScrollView>("logLines");
            menu = new MenuFocus(screen, back);
            log = new MenuFocus(logScreen, back, ScrollLog);
            resume = screen.Q<Button>("resume");
            resume.clicked += Resume;
            screen.Q<Button>("openSettings").clicked += OpenSettings;
            screen.Q<Button>("openLog").clicked += OpenLog;
            screen.Q<Button>("restart").clicked += ConceptRuntime.ReloadCurrentScene;
            screen.Q<Button>("hub").clicked += ConceptRuntime.BackToHub;
            screen.Q<Button>("quit").clicked += ConceptRuntime.Quit;
            logScreen.Q<Button>("logBack").clicked += CloseLog;
        }

        public bool IsOpen => menu.IsOpen;
        public bool IsLogOpen => log.IsOpen;

        public void Open()
        {
            if (ConceptRuntime.Current == null)
            {
                return;
            }
            subtitle.text = ConceptRuntime.Current.Title;
            menu.Open(resume);
            ConceptRuntime.SetPaused(true);
        }

        public void Resume()
        {
            settings.Close();
            CloseLog();
            menu.Close();
            ConceptRuntime.SetPaused(false);
        }

        /// <summary>Esc: closes the topmost sub-panel first.</summary>
        public void Toggle()
        {
            if (!IsOpen)
            {
                Open();
            }
            else if (settings.IsOpen)
            {
                settings.Close();
            }
            else if (log.IsOpen)
            {
                CloseLog();
            }
            else
            {
                Resume();
            }
        }

        /// <summary>The scene changed under the menu.</summary>
        public void ForceClose()
        {
            settings.Close();
            CloseLog();
            menu.Close();
        }

        // One card at a time: the pause card waits out of sight while another one is open. Not with visibility: an element that
        // was hidden cannot take the focus back in the same frame.
        private void ShowCard(bool isShown) => card.style.opacity = isShown ? 1f : 0f;

        private void OpenSettings()
        {
            ShowCard(false);
            settings.Open(() => ShowCard(true));
        }

        private void CloseLog()
        {
            ShowCard(true);
            log.Close();
        }

        private void OpenLog()
        {
            ShowCard(false);
            logLines.Clear();
            var history = toasts.History;
            for (int i = history.Count - 1; i >= Mathf.Max(0, history.Count - LogLines); i--)
            {
                var entry = history[i];
                Add(ToastFeed.ClassOf(entry.Kind), ToastFeed.SignOf(entry.Kind), TimeText(entry.Time), entry.Text);
            }
            if (history.Count == 0)
            {
                Add(ToastFeed.ClassOf(ToastKind.Info), ToastFeed.SignOf(ToastKind.Info), "", "Nothing has happened yet.");
            }
            logLines.scrollOffset = Vector2.zero;
            log.Open();
        }

        private void Add(string kindClass, string sign, string time, string text)
        {
            var line = logLine.Instantiate();
            line.AddToClassList(kindClass);
            line.Q<Label>("sign").text = sign;
            line.Q<Label>("time").text = time;
            line.Q<Label>("text").text = text;
            logLines.Add(line);
        }

        private VisualElement ScrollLog(VisualElement focused, NavigationMoveEvent.Direction direction)
        {
            const float step = 90f;
            float by = direction == NavigationMoveEvent.Direction.Down ? step : direction == NavigationMoveEvent.Direction.Up ? -step : 0f;
            logLines.scrollOffset += new Vector2(0f, by);
            return focused;
        }

        private static string TimeText(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }
}
