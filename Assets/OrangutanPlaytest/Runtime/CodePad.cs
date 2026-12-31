using System;
using System.Collections.Generic;
using ConceptGames;
using OrangutanSandbox;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Orangutan.Playtest
{
    /// <summary>
    /// The page to enter a game code: picked key by key with a controller or the mouse, typed on a keyboard, or pasted. It only
    /// collects the characters; what they are worth is up to the panel.
    /// </summary>
    internal sealed class CodePad
    {
        private const string KeyClass = "key";
        private const string RowClass = "row";
        private const char Missing = '·';

        private readonly List<List<VisualElement>> rows = new List<List<VisualElement>>();
        private readonly Label shown;
        private readonly Button join, erase;
        private readonly Action paste;
        private readonly InputAction eraseAction;      // a controller has no Backspace
        private readonly MenuFocus focus;
        private string code = "";

        public CodePad(VisualElement page, Action paste, Action back)
        {
            this.paste = paste;
            shown = page.Q<Label>("typed");
            join = page.Q<Button>("join");
            erase = page.Q<Button>("erase");
            page.Query(className: RowClass).ForEach(row => rows.Add(row.Query(className: MenuFocus.ItemClass).ToList()));
            rows.Add(new List<VisualElement> { join });
            rows.Add(new List<VisualElement> { page.Q("joinBack") });
            page.Query<Button>(className: KeyClass).ForEach(key => key.clicked += () => Add(key.text[0], false));
            erase.clicked += Erase;
            page.Q<Button>("paste").clicked += paste;
            eraseAction = InputSystem.actions.FindAction(InputNames.Erase, true);
            page.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            focus = new MenuFocus(page, back, Next);
            Refresh();
        }

        public string Code
        {
            get => code;
            set
            {
                code = value ?? "";
                Refresh();
                if (join.enabledSelf && focus.IsOpen)
                {
                    focus.Focus(join);
                }
            }
        }

        /// <summary>Starts at the first key, or at Join when the code of the last time is still there.</summary>
        public void Open()
        {
            if (!focus.IsOpen)
            {
                eraseAction.performed += OnErase;
                focus.Open(join.enabledSelf ? join : rows[0][0]);
            }
        }

        public void Close()
        {
            eraseAction.performed -= OnErase;
            focus.Close();
        }

        private void OnErase(InputAction.CallbackContext context) => Erase();

        private void Add(char c, bool isTyped)
        {
            if (code.Length >= PlaytestInvite.CodeLength)
            {
                return;
            }
            code += char.ToUpperInvariant(c);
            Refresh();
            // Enter must join and not press the key the focus happens to be on
            if (join.enabledSelf)
            {
                focus.Focus(join);
            }
            else if (isTyped && focus.Focused != null && focus.Focused.ClassListContains(KeyClass))
            {
                focus.Focus(erase);
            }
        }

        private void Erase()
        {
            if (code.Length > 0)
            {
                code = code.Substring(0, code.Length - 1);
                Refresh();
            }
        }

        private void Refresh()
        {
            shown.text = PlaytestInvite.Show(code.PadRight(PlaytestInvite.CodeLength, Missing));
            join.SetEnabled(code.Length >= PlaytestInvite.CodeLength);
        }

        private void OnKey(KeyDownEvent e)
        {
            if (e.actionKey)
            {
                if (e.keyCode == UnityEngine.KeyCode.V)
                {
                    e.StopPropagation();
                    paste();
                }
                return;
            }
            if (e.keyCode == UnityEngine.KeyCode.Backspace || e.keyCode == UnityEngine.KeyCode.Delete)
            {
                e.StopPropagation();
                Erase();
                return;
            }
            char c = char.ToUpperInvariant(e.character);
            if (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')
            {
                e.StopPropagation();
                Add(c, true);
            }
        }

        private VisualElement Next(VisualElement from, NavigationMoveEvent.Direction direction)
        {
            // W, A, S and D also move through every menu. Here a letter is a letter.
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed))
            {
                return from;
            }
            int row = rows.FindIndex(r => r.Contains(from));
            if (row < 0)
            {
                return null;
            }
            int column = rows[row].IndexOf(from);
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Left:
                case NavigationMoveEvent.Direction.Right:
                    int side = direction == NavigationMoveEvent.Direction.Right ? 1 : -1;
                    return rows[row][(column + side + rows[row].Count) % rows[row].Count];
                case NavigationMoveEvent.Direction.Up:
                case NavigationMoveEvent.Direction.Down:
                    int step = direction == NavigationMoveEvent.Direction.Down ? 1 : -1;
                    float place = (column + 0.5f) / rows[row].Count;
                    do
                    {
                        row = (row + step + rows.Count) % rows.Count;
                    }
                    while (!rows[row][0].enabledInHierarchy);
                    return rows[row][(int)(place * rows[row].Count)];
                default:
                    return null;
            }
        }
    }
}
