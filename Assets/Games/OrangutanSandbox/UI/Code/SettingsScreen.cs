using System;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The settings card: pages of plain rows. Changes work and are saved at once. Made for any root that contains
    /// UI/Settings.uxml, so the start screen can use the same card. Without a player at this machine there is nothing to say
    /// about cameras and keys, and those pages stay away.
    /// </summary>
    public sealed class SettingsScreen
    {
        private const float VolumeStep = 0.05f;
        private const string TabOn = "tab--on";
        private const string Heading = "heading";
        private static readonly string[] HoldNames = { "Hold", "Press on, press off" };
        private static readonly string[] KeepMovingNames = { "On", "Press on, press off", "Off" };
        private static readonly string[] ShowNames = { "When needed", "Always", "Off" };
        private static readonly string[] PageNames = { "sound", "display", "access", "camera", "controls" };
        private const int PagesWithoutPlayer = 3;
        private const long WindowDelay = 250;           // ms; the window changes a moment after it was asked to
        private static readonly int[] FrameLimits = { 0, 30, 60, 90, 120, 144, 165, 240 };

        private readonly SandboxOptions options;
        private readonly VisualElement[] pages = new VisualElement[PageNames.Length];
        private readonly Button[] tabs = new Button[PageNames.Length];
        private readonly VisualElement root;
        private readonly ScrollView scroll;
        private readonly LocalPlayerInput player;
        private readonly ControlsPage controls;
        private readonly int pageCount;

        public SettingsScreen(VisualElement root, SandboxOptions options, LocalPlayerInput player = null)
        {
            this.player = player;
            pageCount = player != null ? PageNames.Length : PagesWithoutPlayer;
            this.root = root;
            this.options = options;
            scroll = root.Q<ScrollView>("settingsScroll");
            for (int i = 0; i < PageNames.Length; i++)
            {
                int page = i;
                pages[i] = root.Q(PageNames[i] + "Page");
                tabs[i] = root.Q<Button>(PageNames[i] + "Tab");
                tabs[i].clicked += () => Open(page);
                tabs[i].style.display = i < pageCount ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Volume("master", () => ConceptSettings.Master, v => ConceptSettings.Master = v);
            Volume("music", () => ConceptSettings.Music, v => ConceptSettings.Music = v);
            Volume("sfx", () => ConceptSettings.Sfx, v => ConceptSettings.Sfx = v);

            Row("quality").Bind(QualityName, StepQuality);
            Switch("vsync", () => ConceptSettings.VSync, v => ConceptSettings.VSync = v);
            Row("frameLimit").Bind(FrameLimitName, StepFrameLimit);
            Switch("fullscreen", () => ConceptSettings.Fullscreen, v =>
            {
                ConceptSettings.Fullscreen = v;
                root.schedule.Execute(Refresh).ExecuteLater(WindowDelay);
            });
            Row("resolution").Bind(() => ConceptScreen.Size.x + " x " + ConceptScreen.Size.y, d =>
            {
                ConceptScreen.StepSize(d);
                root.schedule.Execute(Refresh).ExecuteLater(WindowDelay);
            });
            Row("edge").Bind(() => options.ScreenEdge + " %", d => options.ScreenEdge += d);
            Row("map").Bind(() => ShowNames[(int)options.Map], d => options.Map = (HudShow)Turn((int)options.Map, d, ShowNames.Length));
            Row("job").Bind(() => ShowNames[(int)options.Job], d => options.Job = (HudShow)Turn((int)options.Job, d, ShowNames.Length));

            Row("text").Bind(() => options.TextSize + " %", d => options.TextSize += d * SandboxOptions.TextStep);
            Switch("contrast", () => options.HighContrast, v => options.HighContrast = v);
            Switch("calm", () => options.ReduceMotion, v => options.ReduceMotion = v);
            Switch("flashes", () => options.ReduceFlashes, v => options.ReduceFlashes = v);
            Row("shake").Bind(() => options.ReduceMotion ? "Off, reduce motion is on" : OnOff(ConceptSettings.ScreenShake),
                _ => ConceptSettings.ScreenShake = !ConceptSettings.ScreenShake);
            if (player != null)
            {
                BindPlayer();
                controls = new ControlsPage(root, player);
                controls.FocusWanted += e => FocusWanted?.Invoke(e);
            }
            else
            {
                root.Q("ask").style.display = DisplayStyle.None;
                Row("holdUse").style.display = Row("holdBrake").style.display = DisplayStyle.None;
            }
            Open(0);
        }

        /// <summary>A question opened or closed, and this should have the focus now.</summary>
        public event Action<VisualElement> FocusWanted;

        public ControlsPage Controls => controls;

        public bool IsAsking => controls != null && controls.IsAsking;

        /// <summary>The next key or button becomes the new one for an action.</summary>
        public bool IsListening => controls != null && controls.IsListening;

        /// <summary>The menu ignores keys and buttons for a moment, see <see cref="ControlsPage.IsDeaf"/>.</summary>
        public bool IsDeaf => controls != null && controls.IsDeaf;

        /// <summary>What can have the focus now: the card, or only the question on top of it.</summary>
        public VisualElement FocusRoot => IsAsking ? controls.Ask.Root : root;

        public void Enter() => controls?.Enter();

        public void Leave() => controls?.Leave();

        public void Tick(float seconds) => controls?.Tick(seconds);

        /// <summary>Closes a question. False when there is none and the whole card may go.</summary>
        public bool TakeBack() => controls != null && controls.TakeBack();

        /// <summary>The heading above the first row of a group, so that scrolling up to the row shows it too.</summary>
        public static VisualElement WithHeading(VisualElement row)
        {
            int above = row.parent.IndexOf(row) - 1;
            return above >= 0 && row.parent[above].ClassListContains(Heading) ? row.parent[above] : row;
        }

        private InputOptions Input => player.Player.Options;

        private void BindPlayer()
        {
            Speed("mouseSpeedX", () => Input.MouseSpeed.x, v => Input.MouseSpeed = new Vector2(v, Input.MouseSpeed.y));
            Speed("mouseSpeedY", () => Input.MouseSpeed.y, v => Input.MouseSpeed = new Vector2(Input.MouseSpeed.x, v));
            Switch("mouseInvert", () => Input.InvertMouseY, v => Input.InvertMouseY = v);
            Speed("stickSpeedX", () => Input.StickSpeed.x, v => Input.StickSpeed = new Vector2(v, Input.StickSpeed.y));
            Speed("stickSpeedY", () => Input.StickSpeed.y, v => Input.StickSpeed = new Vector2(Input.StickSpeed.x, v));
            Switch("stickInvert", () => Input.InvertStickY, v => Input.InvertStickY = v);
            root.Q<Button>("cameraReset").clicked += () =>
            {
                Input.ResetLook();
                Refresh();
            };
            Row("keepMoving").Bind(() => KeepMovingNames[(int)Input.KeepMoving], d => Input.KeepMoving = (KeepMovingMode)Turn((int)Input.KeepMoving, d, KeepMovingNames.Length));
            Row("holdUse").Bind(() => HoldNames[Input.ToggleUse ? 1 : 0], _ => Input.ToggleUse = !Input.ToggleUse);
            Row("holdBrake").Bind(() => HoldNames[Input.ToggleHandbrake ? 1 : 0], _ => Input.ToggleHandbrake = !Input.ToggleHandbrake);
        }

        public int Page { get; private set; }

        /// <summary>The tab that stands for all of them in the up and down order.</summary>
        public Button Tab => tabs[Page];

        public bool IsTab(VisualElement e) => Array.IndexOf(tabs, e) >= 0;

        public void Turn(int direction) => Open(Turn(Page, direction, pageCount));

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

        public void Refresh()
        {
            root.Query<OptionRow>().ForEach(row => row.Refresh());
            controls?.Refresh();
        }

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

        private static string FrameLimitName()
        {
            if (ConceptSettings.VSync)
            {
                return "Off, vertical sync is on";
            }
            return ConceptSettings.FrameLimit == 0 ? "Off" : ConceptSettings.FrameLimit + " per second";
        }

        private static void StepFrameLimit(int direction)
        {
            if (!ConceptSettings.VSync)
            {
                int now = Mathf.Max(0, Array.IndexOf(FrameLimits, ConceptSettings.FrameLimit));
                ConceptSettings.FrameLimit = FrameLimits[Turn(now, direction, FrameLimits.Length)];
            }
        }

        private OptionRow Row(string name) => root.Q<OptionRow>(name);

        private void Switch(string name, Func<bool> get, Action<bool> set) =>
            Row(name).Bind(() => OnOff(get()), _ =>
            {
                set(!get());
                Refresh();
            });

        /// <summary>In whole steps of the config, so that 100 % can always be found again.</summary>
        private void Speed(string name, Func<float> get, Action<float> set)
        {
            const float Slow = InputOptions.SlowestSpeed, Fast = InputOptions.FastestSpeed;
            float size = player.Player.Config.SpeedStep;
            Row(name).Bind(() => Mathf.RoundToInt(get() * 100f) + " %",
                d => set(Mathf.Round(get() / size + d) * size),
                () => Mathf.InverseLerp(Slow, Fast, get()),
                share => set(Mathf.Round(Mathf.Lerp(Slow, Fast, share) / size) * size));
        }

        private void Volume(string name, Func<float> get, Action<float> set) =>
            Row(name).Bind(() => Mathf.RoundToInt(get() * 100f) + " %", d => set(Mathf.Round(get() / VolumeStep + d) * VolumeStep), get, set);
    }
}
