using System;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The settings card: four pages of plain rows. Changes work and are saved at once. Made for any root that contains
    /// UI/Settings.uxml, so the start screen can use the same card.
    /// </summary>
    public sealed class SettingsScreen
    {
        private const float VolumeStep = 0.05f;
        private const string TabOn = "tab--on";
        private static readonly string[] ShowNames = { "When needed", "Always", "Off" };
        private static readonly string[] PageNames = { "sound", "display", "access", "controls" };

        private readonly SandboxOptions options;
        private readonly VisualElement[] pages = new VisualElement[PageNames.Length];
        private readonly Button[] tabs = new Button[PageNames.Length];
        private readonly VisualElement root;
        private readonly ScrollView scroll;

        public SettingsScreen(VisualElement root, SandboxOptions options)
        {
            this.root = root;
            this.options = options;
            scroll = root.Q<ScrollView>("settingsScroll");
            for (int i = 0; i < PageNames.Length; i++)
            {
                int page = i;
                pages[i] = root.Q(PageNames[i] + "Page");
                tabs[i] = root.Q<Button>(PageNames[i] + "Tab");
                tabs[i].clicked += () => Open(page);
            }
            Volume("master", () => ConceptSettings.Master, v => ConceptSettings.Master = v);
            Volume("music", () => ConceptSettings.Music, v => ConceptSettings.Music = v);
            Volume("sfx", () => ConceptSettings.Sfx, v => ConceptSettings.Sfx = v);

            Row("quality").Bind(QualityName, StepQuality);
            Switch("fullscreen", () => ConceptSettings.Fullscreen, v =>
            {
                ConceptSettings.Fullscreen = v;
                root.schedule.Execute(Refresh).ExecuteLater(250);       // the window changes a moment later
            });
            Row("edge").Bind(() => options.ScreenEdge + " %", d => options.ScreenEdge += d);
            Row("map").Bind(() => ShowNames[(int)options.Map], d => options.Map = (HudShow)Turn((int)options.Map, d, ShowNames.Length));
            Row("job").Bind(() => ShowNames[(int)options.Job], d => options.Job = (HudShow)Turn((int)options.Job, d, ShowNames.Length));

            Row("text").Bind(() => options.TextSize + " %", d => options.TextSize += d * SandboxOptions.TextStep);
            Switch("contrast", () => options.HighContrast, v => options.HighContrast = v);
            Switch("calm", () => options.ReduceMotion, v => options.ReduceMotion = v);
            Row("shake").Bind(() => options.ReduceMotion ? "Off, reduce motion is on" : OnOff(ConceptSettings.ScreenShake),
                _ => ConceptSettings.ScreenShake = !ConceptSettings.ScreenShake);
            Open(0);
        }

        public int Page { get; private set; }

        /// <summary>The tab that stands for all four in the up and down order.</summary>
        public Button Tab => tabs[Page];

        public bool IsTab(VisualElement e) => Array.IndexOf(tabs, e) >= 0;

        public void Turn(int direction) => Open(Turn(Page, direction, PageNames.Length));

        public void Open(int page)
        {
            Page = page;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].style.display = i == page ? DisplayStyle.Flex : DisplayStyle.None;
                tabs[i].EnableInClassList(TabOn, i == page);
            }
            scroll.scrollOffset = Vector2.zero;
            Refresh();
        }

        public void Refresh() => root.Query<OptionRow>().ForEach(row => row.Refresh());

        private static int Turn(int value, int by, int count) => ((value + by) % count + count) % count;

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
                ConceptSettings.Quality = Turn(ConceptSettings.Quality, direction, count);
            }
        }

        private OptionRow Row(string name) => root.Q<OptionRow>(name);

        private void Switch(string name, Func<bool> get, Action<bool> set) =>
            Row(name).Bind(() => OnOff(get()), _ =>
            {
                set(!get());
                Refresh();
            });

        private void Volume(string name, Func<float> get, Action<float> set) =>
            Row(name).Bind(() => Mathf.RoundToInt(get() * 100f) + " %", d => set(Mathf.Round(get() / VolumeStep + d) * VolumeStep), get, set);
    }
}
