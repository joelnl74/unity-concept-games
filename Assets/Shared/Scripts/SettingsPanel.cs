using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>Volume, quality, fullscreen and screen-shake settings. Opened from the hub and the pause menu. Saved at once.</summary>
    public sealed class SettingsPanel
    {
        private const float VolumeStep = 0.05f;
        private const long WindowChangeMs = 250;

        private readonly VisualElement screen;
        private readonly MenuFocus menu;
        private Action onClose;

        public SettingsPanel(VisualElement screen, Action back)
        {
            this.screen = screen;
            menu = new MenuFocus(screen, back);
            Volume("master", () => ConceptSettings.Master, v => ConceptSettings.Master = v);
            Volume("music", () => ConceptSettings.Music, v => ConceptSettings.Music = v);
            Volume("sfx", () => ConceptSettings.Sfx, v => ConceptSettings.Sfx = v);
            Row("quality").Bind(QualityName, StepQuality);
            Row("fullscreen").Bind(() => OnOff(ConceptSettings.Fullscreen), _ =>
            {
                ConceptSettings.Fullscreen = !ConceptSettings.Fullscreen;
                screen.schedule.Execute(Refresh).ExecuteLater(WindowChangeMs);
            });
            Row("shake").Bind(() => OnOff(ConceptSettings.ScreenShake), _ => ConceptSettings.ScreenShake = !ConceptSettings.ScreenShake);
            screen.Q<Button>("settingsBack").clicked += Close;
        }

        public bool IsOpen => menu.IsOpen;

        /// <summary>"closed" is called once, when the player leaves the settings again.</summary>
        public void Open(Action closed)
        {
            onClose = closed;
            Refresh();
            menu.Open(Row("master"));
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            menu.Close();
            var call = onClose;
            onClose = null;
            call?.Invoke();
        }

        private void Refresh() => screen.Query<SettingRow>().ForEach(row => row.Refresh());

        private static string OnOff(bool on) => on ? "On" : "Off";

        private static string QualityName()
        {
            var names = QualitySettings.names;
            int level = ConceptSettings.Quality;
            return level < names.Length ? names[level] : "Default";
        }

        private static void StepQuality(int direction)
        {
            int count = QualitySettings.names.Length;
            if (count > 0)
            {
                ConceptSettings.Quality = (ConceptSettings.Quality + direction + count) % count;
            }
        }

        private SettingRow Row(string name) => screen.Q<SettingRow>(name);

        private void Volume(string name, Func<float> get, Action<float> set) =>
            Row(name).Bind(() => Mathf.RoundToInt(get() * 100f) + " %", d => set(Mathf.Round(get() / VolumeStep + d) * VolumeStep), get, set);
    }
}
