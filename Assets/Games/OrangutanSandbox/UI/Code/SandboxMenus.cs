using System.Collections.Generic;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// Pause, settings, event log and the debug panel of this game. It reads no keys: whoever owns input calls
    /// <see cref="Back"/>, <see cref="TurnPage"/> and <see cref="ToggleDebug"/>. Moving, submitting and cancelling come in as
    /// UI Toolkit navigation events, which exist for keyboard and controller with the old and the new input system.
    /// </summary>
    public sealed partial class SandboxMenus : MonoBehaviour
    {
        private const string Item = "menu-item";
        private const float ScrollStep = 90f;

        [SerializeField] private UIDocument document;

        private readonly Dictionary<MenuScreen, VisualElement> cards = new();
        private readonly Dictionary<MenuScreen, VisualElement> remembered = new();
        private readonly List<VisualElement> items = new();
        private SandboxGame game;
        private IActionLabels labels;
        private VisualElement root;
        private VisualElement safe;
        private VisualElement overlay;
        private VisualElement help;
        private VisualElement submitHelp;
        private VisualElement changeHelp;
        private VisualElement pageHelp;
        private Label backHelp;
        private ScrollView logScroll;
        private SettingsScreen settings;
        private DebugScreen debug;
        private int lastBackFrame = -10;

        public MenuScreen Screen { get; private set; }
        public bool IsOpen => Screen != MenuScreen.None;
        public bool IsDebugOpen => debug != null && debug.IsOpen;
        public SettingsScreen Settings => settings;

        /// <summary>Off in co-op: the menu then only takes this player's input and the other one plays on.</summary>
        public bool StopsTime { get; set; } = true;

        public IActionLabels Labels
        {
            get => labels;
            set
            {
                if (labels != null)
                {
                    labels.Changed -= RefreshKeys;
                }
                labels = value;
                labels.Changed += RefreshKeys;
                RefreshKeys();
            }
        }

        public void Init(SandboxGame owner)
        {
            game = owner;
            Labels = game.Hud.Labels;
            game.Options.Changed += ApplyOptions;
        }

        private void Start() => Bind();

        private void Update()
        {
            if (Bind())
            {
                debug.Tick(Time.unscaledDeltaTime);
                settings.Tick(Time.unscaledDeltaTime);
                backpack?.Tick();
            }
        }

        private void OnDestroy()
        {
            settings?.Leave();
            backpack?.Collection.Close();       // its pictures
            if (labels != null)
            {
                labels.Changed -= RefreshKeys;
            }
            if (game != null && game.Options != null)
            {
                game.Options.Changed -= ApplyOptions;
            }
        }

        /// <summary>One step back: from a page to the pause menu, from there to the game. From the game it opens the menu.</summary>
        public void Back()
        {
            // Escape can arrive twice, from the input code and as UI Toolkit's cancel event
            if (Time.frameCount - lastBackFrame <= 1)
            {
                return;
            }
            lastBackFrame = Time.frameCount;
            if (settings != null && settings.TakeBack() || TakeBackLeaving())
            {
                return;
            }
            switch (Screen)
            {
                case MenuScreen.None:
                    Open();
                    break;
                case MenuScreen.Pause:
                case MenuScreen.Found:
                case MenuScreen.Shop:
                    Resume();
                    break;
                case MenuScreen.Backpack when isBackpackDirect:
                    Resume();
                    break;
                default:
                    Show(MenuScreen.Pause);
                    break;
            }
        }

        public void Open()
        {
            if (!Bind() || IsOpen)
            {
                return;
            }
            remembered.Clear();
            Show(MenuScreen.Pause);
            if (StopsTime)
            {
                ConceptRuntime.SetPaused(true);
            }
        }

        public void Resume()
        {
            if (!IsOpen)
            {
                return;
            }
            Show(MenuScreen.None);
            ConceptRuntime.SetPaused(false);
        }

        /// <summary>Next or previous page of the settings, the backpack or a shop: shoulder buttons, or Tab.</summary>
        public void TurnPage(int direction)
        {
            if (Screen == MenuScreen.Backpack)
            {
                Focus(backpack.Turn(direction));
                return;
            }
            if (Screen == MenuScreen.Shop)
            {
                Focus(shop.Turn());
                return;
            }
            if (Screen != MenuScreen.Settings || settings.IsAsking || settings.IsDeaf)
            {
                return;
            }
            settings.Turn(direction);
            Focus(settings.Tab);
        }

        public void ToggleDebug()
        {
            if (Bind())
            {
                debug.Toggle();
            }
        }

        /// <summary>UIDocument makes its tree when it is enabled and again when the UXML changes, so look before each use.</summary>
        private bool Bind()
        {
            var now = document.rootVisualElement;
            if (now == root)
            {
                return root != null;
            }
            root = now;
            if (root == null)
            {
                return false;
            }
            safe = Find<VisualElement>("safe");
            overlay = Find<VisualElement>("overlay");
            help = Find<VisualElement>("help");
            submitHelp = Find<VisualElement>("submitHelp");
            changeHelp = Find<VisualElement>("changeHelp");
            pageHelp = Find<VisualElement>("pageHelp");
            backHelp = Find<Label>("backHelp");
            logScroll = Find<ScrollView>("logScroll");
            cards.Clear();
            remembered.Clear();
            cards[MenuScreen.Pause] = Find<VisualElement>("pause");
            cards[MenuScreen.Settings] = Find<VisualElement>("settings");
            cards[MenuScreen.Log] = Find<VisualElement>("log");
            Find<Label>("pauseGame").text = game.Title;
            Click("resume", Resume);
            Click("openSettings", () => Show(MenuScreen.Settings));
            Click("openLog", () => Show(MenuScreen.Log));
            Click("settingsBack", () => Show(MenuScreen.Pause));
            Click("logBack", () => Show(MenuScreen.Pause));
            BindLeaving();
            BindCosmetics();
            BindInvite();
            BindShop();
            settings?.Leave();
            settings = new SettingsScreen(cards[MenuScreen.Settings], game.Options, game.LocalPlayer);
            settings.FocusWanted += OnFocusWanted;
            debug = new DebugScreen(Find<VisualElement>("debug"), game);
            overlay.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            overlay.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            overlay.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
            overlay.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            overlay.RegisterCallback<FocusOutEvent>(OnFocusOut);
            overlay.Query<ScrollView>().ForEach(view =>
            {
                view.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => KeepInView(view));
                view.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => KeepInView(view));
            });
            Show(Screen);
            ApplyOptions();
            RefreshKeys();
            return true;
        }

        private T Find<T>(string part) where T : VisualElement
        {
            return root.Q<T>(part) ?? throw new MissingReferenceException("Menus.uxml needs a " + typeof(T).Name + " named \"" + part + "\" (UIDocument on " + name + ").");
        }

        private void Click(string button, System.Action action) => Find<Button>(button).clicked += action;

        private void ApplyOptions()
        {
            if (root != null)
            {
                game.Options.ApplyTo(root, safe);
            }
        }

        private void RefreshKeys()
        {
            root?.Query<KeyChip>().ForEach(chip => chip.Refresh(labels));
            settings?.Refresh();
        }

        private void Show(MenuScreen next)
        {
            CloseLeaving();
            Remember();
            LeaveCosmetics(Screen, next);
            if (next != MenuScreen.Settings)
            {
                settings.Leave();
            }
            else if (Screen != next)
            {
                settings.Enter();
            }
            Screen = next;
            overlay.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var card in cards)
            {
                card.Value.style.display = card.Key == next ? DisplayStyle.Flex : DisplayStyle.None;
            }
            ShowHelp(next);
            ShowPauseReason();
            if (next == MenuScreen.Settings)
            {
                settings.Refresh();
            }
            else if (next == MenuScreen.Log)
            {
                FillLog();
            }
            EnterCosmetics(next);
            if (!IsOpen)
            {
                root.focusController?.focusedElement?.Blur();
                return;
            }
            FocusCurrent();
        }

        private void ShowHelp(MenuScreen screen)
        {
            // whatever is pressed now becomes the new key, so none of these buttons does what it says
            help.style.visibility = settings.IsListening ? Visibility.Hidden : Visibility.Visible;
            bool isPlain = !settings.IsAsking;      // a question has nothing to change and no pages
            backHelp.text = screen == MenuScreen.Pause && !leaving.IsOpen ? "Resume" : screen == MenuScreen.Found ? "Keep for later" : screen == MenuScreen.Shop ? "Leave" : screen == MenuScreen.Backpack && isBackpackDirect ? "Close" : "Back";
            submitHelp.style.display = screen != MenuScreen.Backpack || backpack.CanSelect ? DisplayStyle.Flex : DisplayStyle.None;
            changeHelp.style.display = screen == MenuScreen.Settings && isPlain ? DisplayStyle.Flex : DisplayStyle.None;
            pageHelp.style.display = screen == MenuScreen.Settings && isPlain || screen == MenuScreen.Backpack || screen == MenuScreen.Shop ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ------------------------------------------------------------------ focus
        // Every screen is one column. Moving through a list we made ourselves is predictable, wraps, and works the same for
        // keys, stick and pad; UI Toolkit's own directional search is not used here.
        private void Remember()
        {
            if (!IsOpen || root.focusController == null)
            {
                return;
            }
            if (root.focusController.focusedElement is VisualElement focused && cards[Screen].Contains(focused))
            {
                remembered[Screen] = focused;
            }
        }

        private void FocusCurrent()
        {
            CollectItems();
            if (items.Count == 0)
            {
                return;
            }
            bool known = remembered.TryGetValue(Screen, out var last) && items.Contains(last);
            Focus(known ? last : items[0]);
        }

        private void CollectItems()
        {
            items.Clear();
            if (!IsOpen)
            {
                return;
            }
            FocusRoot.Query(className: Item).ForEach(e =>
            {
                bool otherTab = Screen == MenuScreen.Settings && settings.IsTab(e) && e != settings.Tab;
                if (!otherTab && e.enabledInHierarchy && IsDisplayed(e))
                {
                    items.Add(e);
                }
            });
        }

        /// <summary>What can have the focus now: a whole card, or only the question on top of it.</summary>
        private VisualElement FocusRoot => Screen == MenuScreen.Settings ? settings.FocusRoot : leaving.IsOpen ? leaving.Root : cards[Screen];

        // The style we set, not the resolved one: a card opened this frame has no resolved style yet.
        private bool IsDisplayed(VisualElement e)
        {
            for (; e != null && e != root; e = e.parent)
            {
                if (e.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }

        private void Focus(VisualElement e)
        {
            e.Focus();
            BringIntoView(e.GetFirstAncestorOfType<ScrollView>(), e);
        }

        private static void BringIntoView(ScrollView view, VisualElement e)
        {
            if (view != null)
            {
                view.ScrollTo(SettingsScreen.WithHeading(e));
                view.ScrollTo(e);
            }
        }

        /// <summary>A card that has just opened, or got larger text, has its size only now.</summary>
        private void KeepInView(ScrollView view)
        {
            if (IsOpen && root.focusController?.focusedElement is VisualElement focused && view.contentContainer.Contains(focused))
            {
                BringIntoView(view, focused);
            }
        }

        private void OnMove(NavigationMoveEvent e)
        {
            e.StopPropagation();
            root.focusController.IgnoreEvent(e);
            if (settings.IsDeaf)
            {
                return;
            }
            var focused = root.focusController.focusedElement as VisualElement;
            if (Screen == MenuScreen.Backpack)
            {
                Focus(backpack.Move(e.direction, focused));
                return;
            }
            if (Screen == MenuScreen.Shop)
            {
                Focus(shop.Move(e.direction, focused));
                return;
            }
            bool page = e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous;
            if (page && Screen == MenuScreen.Settings)
            {
                TurnPage(e.direction == NavigationMoveEvent.Direction.Next ? 1 : -1);
                return;
            }
            if (e.direction == NavigationMoveEvent.Direction.Left || e.direction == NavigationMoveEvent.Direction.Right)
            {
                int side = e.direction == NavigationMoveEvent.Direction.Right ? 1 : -1;
                if (focused is OptionRow row)
                {
                    row.Step(side);
                }
                else if (focused is BindingRow keys)
                {
                    keys.Step(side);
                }
                else if (Screen == MenuScreen.Settings && settings.IsTab(focused))
                {
                    TurnPage(side);
                }
                return;
            }
            int step = e.direction == NavigationMoveEvent.Direction.Down || e.direction == NavigationMoveEvent.Direction.Next ? 1 : -1;
            if (Screen == MenuScreen.Log)
            {
                logScroll.scrollOffset += new Vector2(0f, step * ScrollStep);
                return;
            }
            CollectItems();
            if (items.Count == 0)
            {
                return;
            }
            int at = items.IndexOf(focused);
            var next = items[at < 0 ? 0 : (at + step + items.Count) % items.Count];
            if (next is BindingRow below)
            {
                below.Column = focused is BindingRow above ? above.Column : 0;
            }
            Focus(next);
        }

        /// <summary>A question opened or closed on the settings card.</summary>
        private void OnFocusWanted(VisualElement e)
        {
            ShowHelp(Screen);
            if (Screen == MenuScreen.Settings)
            {
                Focus(e);
            }
        }

        private void OnSubmit(NavigationSubmitEvent e)
        {
            if (settings.IsDeaf)
            {
                e.StopImmediatePropagation();
            }
        }

        private void OnCancel(NavigationCancelEvent e)
        {
            e.StopPropagation();
            Back();
        }

        /// <summary>The mouse moves the same focus as the keys, so only one thing is ever marked.</summary>
        private void OnPointerMove(PointerMoveEvent e)
        {
            if (e.deltaPosition.sqrMagnitude <= 0f)
            {
                return;
            }
            var over = e.target as VisualElement;
            while (over != null && over != overlay && !over.ClassListContains(Item))
            {
                over = over.parent;
            }
            if (over != null && over != overlay && root.focusController.focusedElement != over)
            {
                over.Focus();
            }
        }

        /// <summary>A click next to a button must not leave a controller without a focus.</summary>
        private void OnFocusOut(FocusOutEvent e)
        {
            if (!IsOpen || e.relatedTarget != null)
            {
                return;
            }
            var from = e.target as VisualElement;
            overlay.schedule.Execute(() =>
            {
                if (IsOpen && root.focusController != null && root.focusController.focusedElement == null)
                {
                    CollectItems();
                    if (items.Contains(from))
                    {
                        from.Focus();
                    }
                    else
                    {
                        FocusCurrent();
                    }
                }
            });
        }

        // ------------------------------------------------------------------ event log
        private void FillLog()
        {
            logScroll.Clear();
            var history = game.Hud.Toasts.History;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var entry = history[i];
                var line = new VisualElement();
                line.AddToClassList("log-line");
                var sign = new Label(ToastStack.SignOf(entry.Kind));
                sign.AddToClassList("osb-kind");
                sign.AddToClassList(ToastStack.ClassOf(entry.Kind));
                var time = new Label(((int)entry.Time / 60).ToString("00") + ":" + ((int)entry.Time % 60).ToString("00"));
                time.AddToClassList("log-line__time");
                var text = new Label(entry.Text);
                text.AddToClassList("log-line__text");
                line.Add(sign);
                line.Add(time);
                line.Add(text);
                logScroll.Add(line);
            }
            if (history.Count == 0)
            {
                var empty = new Label("Nothing has happened yet.");
                empty.AddToClassList("log-line__text");
                logScroll.Add(empty);
            }
            logScroll.scrollOffset = Vector2.zero;
        }
    }
}
