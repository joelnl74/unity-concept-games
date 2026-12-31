using System;
using System.Collections.Generic;
using ConceptGames;
using OrangutanSandbox;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Orangutan.Playtest
{
    /// <summary>
    /// The settings card of the town on the first screen: the same page and the same saved values. There is no player here yet,
    /// so the pages for the camera and the controls stay away, see SettingsScreen.
    /// </summary>
    internal sealed class StartSettings
    {
        private const string ItemClass = "menu-item";       // what the menus of the town call an item

        private readonly SettingsScreen screen;
        private readonly MenuFocus focus;
        private readonly VisualElement card;
        private readonly InputAction next, previous;
        private readonly List<VisualElement> items = new List<VisualElement>();

        public StartSettings(VisualElement card, SandboxOptions options, Action back)
        {
            this.card = card;
            screen = new SettingsScreen(card, options);
            focus = new MenuFocus(card, back, Next, ItemClass);
            card.Q<Button>("settingsBack").clicked += back;
            next = InputSystem.actions.FindAction(InputNames.NextPage, true);
            previous = InputSystem.actions.FindAction(InputNames.PreviousPage, true);
        }

        public bool IsOpen => focus.IsOpen;

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }
            next.performed += OnNext;
            previous.performed += OnPrevious;
            screen.Refresh();
            focus.Open(screen.Tab);
        }

        public void Close()
        {
            next.performed -= OnNext;
            previous.performed -= OnPrevious;
            focus.Close();
        }

        private void OnNext(InputAction.CallbackContext context) => focus.Focus(Turn(1));

        private void OnPrevious(InputAction.CallbackContext context) => focus.Focus(Turn(-1));

        private VisualElement Turn(int direction)
        {
            screen.Turn(direction);
            return screen.Tab;
        }

        private VisualElement Next(VisualElement from, NavigationMoveEvent.Direction direction)
        {
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Next:
                    return Turn(1);
                case NavigationMoveEvent.Direction.Previous:
                    return Turn(-1);
                case NavigationMoveEvent.Direction.Left:
                case NavigationMoveEvent.Direction.Right:
                    int side = direction == NavigationMoveEvent.Direction.Right ? 1 : -1;
                    if (screen.IsTab(from))
                    {
                        return Turn(side);
                    }
                    (from as OptionRow)?.Step(side);
                    return from;
            }
            // the tab in front stands for all of them
            items.Clear();
            card.Query(className: ItemClass).ForEach(item =>
            {
                if (item.enabledInHierarchy && IsDisplayed(item) && (!screen.IsTab(item) || item == screen.Tab))
                {
                    items.Add(item);
                }
            });
            int step = direction == NavigationMoveEvent.Direction.Down ? 1 : -1;
            int at = items.IndexOf(from);
            return items[at < 0 ? 0 : (at + step + items.Count) % items.Count];
        }

        private bool IsDisplayed(VisualElement item)
        {
            for (; item != null && item != card; item = item.parent)
            {
                if (item.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
