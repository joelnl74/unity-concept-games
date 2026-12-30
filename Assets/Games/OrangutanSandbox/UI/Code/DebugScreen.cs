using System.Collections.Generic;
using System.Text;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The developers' panel (F3): numbers, time scale, one button per debug command and the feedback switches. Its buttons
    /// come from the game's command list, so they are made here and not in the UXML.
    /// </summary>
    internal sealed class DebugScreen
    {
        private const float RefreshSeconds = 0.1f;
        private const string On = "debug__switch--on";
        private static readonly float[] Speeds = { 0.25f, 1f, 2f, 4f, 8f };

        private readonly VisualElement panel;
        private readonly SandboxGame game;
        private readonly Label status;
        private readonly List<(Button Button, DebugToggle Toggle)> switches = new();
        private readonly StringBuilder text = new();
        private bool isBuilt;
        private float sinceRefresh = 1f;
        private float fpsTime;
        private int frames;
        private int fps;

        public DebugScreen(VisualElement panel, SandboxGame game)
        {
            this.panel = panel;
            this.game = game;
            status = panel.Q<Label>("debugStatus");
            panel.style.display = DisplayStyle.None;
        }

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen && !isBuilt)
            {
                Build();
            }
            panel.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsOpen)
            {
                RefreshSwitches();
                panel.Q<Button>().Focus();
            }
            else
            {
                panel.focusController?.focusedElement?.Blur();
            }
        }

        public void Tick(float seconds)
        {
            frames++;
            fpsTime += seconds;
            if (fpsTime >= 0.5f)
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
            text.Clear();
            text.Append("FPS ").Append(fps).Append("   time x").Append(Time.timeScale.ToString("0.##")).Append("\n\n").Append(game.DebugStatus());
            status.text = text.ToString();
        }

        private void Build()
        {
            isBuilt = true;
            var speeds = panel.Q("debugSpeeds");
            foreach (float speed in Speeds)
            {
                Add(speeds, "speed_" + speed, "x" + speed, () => ConceptRuntime.SetDebugTimeScale(speed));
            }
            var commands = panel.Q("debugCommands");
            foreach (var command in game.DebugCommands)
            {
                Add(commands, "command_" + command.Label, command.Label, () =>
                {
                    command.Run();
                    game.Toast("Debug: " + command.Label, ToastKind.Info, 1.5f);
                });
            }
            panel.Q<Label>("debugTogglesTitle").text = game.DebugTogglesTitle;
            var rows = panel.Q("debugToggles");
            foreach (var row in game.DebugToggles)
            {
                var line = new VisualElement();
                line.AddToClassList("debug__row");
                rows.Add(line);
                Add(line, "row_" + row.Label, row.Label, () =>
                {
                    bool any = false;
                    foreach (var toggle in row.Toggles)
                    {
                        any |= toggle.Get();
                    }
                    foreach (var toggle in row.Toggles)
                    {
                        toggle.Set(!any);
                    }
                    RefreshSwitches();
                }).AddToClassList("debug__row-name");
                foreach (var toggle in row.Toggles)
                {
                    var button = Add(line, "toggle_" + row.Label + "_" + toggle.Label, "", () =>
                    {
                        toggle.Set(!toggle.Get());
                        RefreshSwitches();
                    });
                    button.AddToClassList("debug__switch");
                    switches.Add((button, toggle));
                }
            }
        }

        private static Button Add(VisualElement parent, string name, string label, System.Action action)
        {
            var button = new Button(action) { name = name, text = label };
            button.AddToClassList("debug__button");
            parent.Add(button);
            return button;
        }

        private void RefreshSwitches()
        {
            foreach (var (button, toggle) in switches)
            {
                bool on = toggle.Get();
                button.text = toggle.Label + (on ? " on" : " off");
                button.EnableInClassList(On, on);
            }
        }
    }
}
