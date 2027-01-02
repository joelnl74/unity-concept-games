using System;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Knows the UXML of the lobby and nothing about the party.</summary>
    public sealed class LobbyView : ILobbyView, IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string ChosenClass = "choice--chosen";
        private const string EmptyClass = "seat--computer";
        private const string OwnClass = "seat--own";
        private const string WarriorClass = "seat--warrior";

        private readonly LobbyTexts texts;
        private readonly bool isWithoutKeyboard;
        private readonly VisualElement root;
        private readonly VisualElement door;
        private readonly VisualElement party;
        private readonly TextField nameField;
        private readonly TextField codeField;
        private readonly Label message;
        private readonly Label code;
        private readonly VisualElement codeRow;
        private readonly Label hint;
        private readonly VisualElement heroRow;
        private readonly Button host;
        private readonly Button join;
        private readonly Button copy;
        private readonly Button start;
        private readonly Button leave;
        private readonly Button alone;
        private readonly Button back;
        private readonly Button[] heroes;
        private readonly Action[] heroClicks;
        private readonly VisualElement[] seats = new VisualElement[Battle.PartySize];
        private VisualElement lastFocus;

        /// <param name="isWithoutKeyboard">A click on a field opens the letters as well, as on a Steam Deck.</param>
        public LobbyView(VisualElement root, LobbyTexts texts, bool isWithoutKeyboard)
        {
            this.texts = texts;
            this.isWithoutKeyboard = isWithoutKeyboard;
            this.root = root;
            door = root.Q("door");
            party = root.Q("party");
            nameField = root.Q<TextField>("name");
            codeField = root.Q<TextField>("code");
            message = root.Q<Label>("message");
            code = root.Q<Label>("partyCode");
            codeRow = root.Q("codeRow");
            hint = root.Q<Label>("hint");
            heroRow = root.Q("heroRow");
            host = ButtonOf(root, "host", texts.MakeParty);
            join = ButtonOf(root, "join", texts.Join);
            copy = ButtonOf(root, "copy", texts.Copy);
            start = ButtonOf(root, "start", texts.StartRun);
            leave = ButtonOf(root, "leave", texts.Leave);
            alone = ButtonOf(root, "alone", texts.Alone);
            back = ButtonOf(root, "back", texts.Back);
            heroes = new[] { ButtonOf(root, "mage", texts.NameOf(HeroClass.Mage)), ButtonOf(root, "warrior", texts.NameOf(HeroClass.Warrior)) };
            heroClicks = new Action[] { () => HeroChosen?.Invoke(HeroClass.Mage), () => HeroChosen?.Invoke(HeroClass.Warrior) };
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i] = root.Q($"seat{i}");
            }
            root.Q<Label>("title").text = texts.Title;
            root.Q<Label>("intro").text = texts.Intro;
            root.Q<Label>("nameLabel").text = texts.NameLabel;
            root.Q<Label>("heroLabel").text = texts.HeroLabel;
            root.Q<Label>("codeLabel").text = texts.CodeLabel;
            root.Q<Label>("partyTitle").text = texts.PartyTitle;
            root.Q<Label>("codeHint").text = texts.CodeHint;
            nameField.maxLength = PartyRoom.LongestName;
            codeField.maxLength = TypedText.LongestCode;
            Listen();
        }

        public event Action HostRequested;
        public event Action<string> JoinRequested;
        public event Action<string> NameEntered;
        public event Action<HeroClass> HeroChosen;
        public event Action StartRequested;
        public event Action LeaveRequested;
        public event Action AloneRequested;
        public event Action BackRequested;
        public event Action<string> CopyRequested;
        public event Action<LobbyField, string> LettersRequested;

        public void Dispose()
        {
            nameField.UnregisterValueChangedCallback(OnNameChanged);
            nameField.UnregisterCallback<NavigationSubmitEvent>(OnNameSubmitted, TrickleDown.TrickleDown);
            codeField.UnregisterCallback<NavigationSubmitEvent>(OnCodeSubmitted, TrickleDown.TrickleDown);
            nameField.UnregisterCallback<PointerUpEvent>(OnNameTouched, TrickleDown.TrickleDown);
            codeField.UnregisterCallback<PointerUpEvent>(OnCodeTouched, TrickleDown.TrickleDown);
            host.clicked -= OnHost;
            join.clicked -= OnJoin;
            copy.clicked -= OnCopy;
            start.clicked -= OnStart;
            leave.clicked -= OnLeave;
            alone.clicked -= OnAlone;
            back.clicked -= OnBack;
            for (int i = 0; i < heroes.Length; i++)
            {
                heroes[i].clicked -= heroClicks[i];
            }
        }

        public void ShowName(string name) => nameField.SetValueWithoutNotify(name);

        /// <summary>
        /// Call every frame while somebody has a controller, which can only walk on from a selected button.
        /// Goes back to the last one, or to the main button when that one is no longer there.
        /// </summary>
        public void KeepFocus()
        {
            var focused = root.panel.focusController.focusedElement as VisualElement;
            if (CanHoldFocus(focused))
            {
                lastFocus = focused;
                return;
            }
            VisualElement next = CanHoldFocus(lastFocus) ? lastFocus
                : CanHoldFocus(host) ? host
                : CanHoldFocus(start) ? start
                : leave;
            if (CanHoldFocus(next))
            {
                next.Focus();
            }
        }

        public void ShowPicked(LobbyField field, string text)
        {
            TextField picked = field == LobbyField.Name ? nameField : codeField;
            picked.SetValueWithoutNotify(text);
            lastFocus = picked;
            // Only what is on the screen can be selected, and that is from the next update on
            picked.schedule.Execute(picked.Focus);
        }

        public void Render(in LobbyViewModel viewModel)
        {
            door.EnableInClassList(HiddenClass, viewModel.IsInParty);
            party.EnableInClassList(HiddenClass, !viewModel.IsInParty);
            door.SetEnabled(!viewModel.IsConnecting);
            message.text = viewModel.Message;
            heroRow.EnableInClassList(HiddenClass, !viewModel.CanChooseHero);
            for (int i = 0; i < heroes.Length; i++)
            {
                heroes[i].EnableInClassList(ChosenClass, i == (int)viewModel.Hero);
            }
            if (!viewModel.IsInParty)
            {
                return;
            }
            bool isOtherCode = code.text != viewModel.Code;
            code.text = viewModel.Code;
            codeRow.EnableInClassList(HiddenClass, viewModel.Code.Length == 0);
            if (isOtherCode)
            {
                copy.text = texts.Copy;
            }
            start.EnableInClassList(HiddenClass, !viewModel.CanStart);
            hint.text = viewModel.Hint;
            for (int i = 0; i < seats.Length; i++)
            {
                RenderSeat(seats[i], viewModel.Seats[i]);
            }
        }

        private static void RenderSeat(VisualElement seat, in LobbySeatViewModel viewModel)
        {
            seat.Q<Label>("seatName").text = viewModel.Name;
            seat.Q<Label>("seatHero").text = viewModel.HeroName;
            seat.EnableInClassList(EmptyClass, !viewModel.IsPerson);
            seat.EnableInClassList(OwnClass, viewModel.IsOwn);
            seat.EnableInClassList(WarriorClass, viewModel.Hero == HeroClass.Warrior);
        }

        private static bool CanHoldFocus(VisualElement element)
        {
            if (element?.panel == null || !element.enabledInHierarchy)
            {
                return false;
            }
            for (VisualElement part = element; part != null; part = part.parent)
            {
                if (part.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }

        private static Button ButtonOf(VisualElement root, string name, string text)
        {
            var button = root.Q<Button>(name);
            button.text = text;
            return button;
        }

        private void Listen()
        {
            nameField.RegisterValueChangedCallback(OnNameChanged);
            nameField.RegisterCallback<NavigationSubmitEvent>(OnNameSubmitted, TrickleDown.TrickleDown);
            codeField.RegisterCallback<NavigationSubmitEvent>(OnCodeSubmitted, TrickleDown.TrickleDown);
            nameField.RegisterCallback<PointerUpEvent>(OnNameTouched, TrickleDown.TrickleDown);
            codeField.RegisterCallback<PointerUpEvent>(OnCodeTouched, TrickleDown.TrickleDown);
            host.clicked += OnHost;
            join.clicked += OnJoin;
            copy.clicked += OnCopy;
            start.clicked += OnStart;
            leave.clicked += OnLeave;
            alone.clicked += OnAlone;
            back.clicked += OnBack;
            for (int i = 0; i < heroes.Length; i++)
            {
                heroes[i].clicked += heroClicks[i];
            }
        }

        private void OnNameChanged(ChangeEvent<string> change) => NameEntered?.Invoke(change.newValue);

        private void OnNameSubmitted(NavigationSubmitEvent submitted)
        {
            if (!IsEnterPressed())
            {
                submitted.StopPropagation();
                RequestLetters(LobbyField.Name);
            }
        }

        private void OnCodeSubmitted(NavigationSubmitEvent submitted)
        {
            if (IsEnterPressed())
            {
                JoinRequested?.Invoke(codeField.value);
                return;
            }
            submitted.StopPropagation();
            RequestLetters(LobbyField.Code);
        }

        private void OnNameTouched(PointerUpEvent touched) => OnTouched(touched, LobbyField.Name);

        private void OnCodeTouched(PointerUpEvent touched) => OnTouched(touched, LobbyField.Code);

        private void OnTouched(PointerUpEvent touched, LobbyField field)
        {
            if (isWithoutKeyboard || touched.pointerType == PointerType.touch)
            {
                RequestLetters(field);
            }
        }

        private void RequestLetters(LobbyField field)
        {
            LettersRequested?.Invoke(field, field == LobbyField.Name ? nameField.value : codeField.value);
        }

        private static bool IsPickPressed()
        {
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.isPressed || pad.buttonSouth.wasPressedThisFrame);
        }

        // The event itself does not tell a keyboard from a controller
        private static bool IsEnterPressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.enterKey.isPressed || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.isPressed || keyboard.numpadEnterKey.wasPressedThisFrame);
        }

        private void OnHost() => HostRequested?.Invoke();

        // The D-pad reaches this button before the field next to it
        private void OnJoin()
        {
            if (codeField.value.Length == 0 && IsPickPressed())
            {
                RequestLetters(LobbyField.Code);
                return;
            }
            JoinRequested?.Invoke(codeField.value);
        }

        private void OnCopy()
        {
            copy.text = texts.Copied;
            CopyRequested?.Invoke(code.text);
        }

        private void OnStart() => StartRequested?.Invoke();

        private void OnLeave() => LeaveRequested?.Invoke();

        private void OnAlone() => AloneRequested?.Invoke();

        private void OnBack() => BackRequested?.Invoke();
    }
}
