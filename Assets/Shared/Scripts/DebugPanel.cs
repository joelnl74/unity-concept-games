using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>
    /// F3 (or the backquote key) toggles a debug panel: FPS, time scale, the game's own status text and one button per
    /// <see cref="DebugCommand"/> the current game exposes.
    /// </summary>
    public sealed class DebugPanel
    {
        private const float RefreshSeconds = 0.1f, FpsSeconds = 0.5f;
        private static readonly float[] Speeds = { 0.25f, 1f, 2f, 4f, 8f };

        private readonly VisualElement panel;
        private readonly VisualElement commands;
        private readonly Label status;
        private readonly VisualTreeAsset commandButton;
        private readonly ToastFeed toasts;
        private readonly StringBuilder text = new();
        private IConceptGame builtFor;
        private float sinceRefresh, fpsTime;
        private int frames, fps;

        public DebugPanel(VisualElement panel, VisualTreeAsset commandButton, ToastFeed toasts)
        {
            this.panel = panel;
            this.commandButton = commandButton;
            this.toasts = toasts;
            status = panel.Q<Label>("debugStatus");
            commands = panel.Q("debugCommands");
            for (int i = 0; i < Speeds.Length; i++)
            {
                float speed = Speeds[i];
                panel.Q<Button>("speed" + i).clicked += () => ConceptRuntime.SetDebugTimeScale(speed);
            }
            panel.style.display = DisplayStyle.None;
        }

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            panel.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            sinceRefresh = RefreshSeconds;
            if (IsOpen)
            {
                Tick(0f);
                panel.Q<Button>().Focus();
            }
            else
            {
                (panel.focusController?.focusedElement)?.Blur();
                MenuFocus.RefocusTop();
            }
        }

        public void Tick(float seconds)
        {
            frames++;
            fpsTime += seconds;
            if (fpsTime >= FpsSeconds)
            {
                fps = Mathf.RoundToInt(frames / fpsTime);
                frames = 0;
                fpsTime = 0f;
            }
            sinceRefresh += seconds;
            if (!IsOpen || sinceRefresh < RefreshSeconds)
            {
                return;
            }
            sinceRefresh = 0f;
            if (builtFor != ConceptRuntime.Current)
            {
                ListCommands();
            }
            text.Clear();
            text.Append("FPS ").Append(fps).Append("   time x").Append(Time.timeScale.ToString("0.##"));
            text.Append("   ").Append(SceneManager.GetActiveScene().name).Append("\n\n");
            text.Append(builtFor != null ? builtFor.DebugStatus() : "(no game running - this is the hub)");
            status.text = text.ToString();
        }

        private void ListCommands()
        {
            builtFor = ConceptRuntime.Current;
            commands.Clear();
            if (builtFor?.DebugCommands == null)
            {
                return;
            }
            foreach (var command in builtFor.DebugCommands)
            {
                var button = commandButton.Instantiate().Q<Button>();
                button.text = command.Label;
                button.clicked += () =>
                {
                    command.Run();
                    toasts.Show("Debug: " + command.Label, ToastKind.Info, 1.5f);
                };
                commands.Add(button);
            }
        }
    }
}
