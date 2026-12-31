using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>
    /// One full-screen menu: shows and hides it and moves the focus through its items, the elements with the class
    /// "cg-item". One item always has the focus, so the menu works with keys or a controller alone. The order is the order in
    /// the UXML and wraps; a screen with a second dimension passes its own rule. UI Toolkit's directional search is not used.
    /// </summary>
    public sealed partial class MenuFocus
    {
        public const string ItemClass = "cg-item";

        // a menu that closes gives the focus back to the one below it, also when that belongs to another document
        [AutoStaticsCleanup] private static readonly List<MenuFocus> Stack = new();

        private readonly VisualElement screen;
        private readonly Action back;
        private readonly Func<VisualElement, NavigationMoveEvent.Direction, VisualElement> rule;
        private readonly string itemClass;
        private readonly List<VisualElement> items = new();
        private VisualElement remembered;
        private ScrollView list;
        private int openedFrame;

        /// <summary>"rule" gives the next item for a direction, or null for the plain order. "itemClass" is for a page made for another menu.</summary>
        public MenuFocus(VisualElement screen, Action back, Func<VisualElement, NavigationMoveEvent.Direction, VisualElement> rule = null, string itemClass = ItemClass)
        {
            this.itemClass = itemClass;
            this.screen = screen;
            this.back = back;
            this.rule = rule;
            screen.style.display = DisplayStyle.None;
            screen.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            screen.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            screen.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            screen.RegisterCallback<FocusOutEvent>(OnFocusOut);
        }

        public bool IsOpen { get; private set; }

        /// <summary>True while a menu covers the game.</summary>
        public static bool IsAnyOpen => Stack.Count > 0;

        /// <summary>Keys or a controller moved the focus here. The mouse passing over an item does not count.</summary>
        public event Action<VisualElement> Moved;

        public VisualElement Focused => screen.focusController?.focusedElement as VisualElement;

        private bool IsOnTop => IsOpen && Stack[Stack.Count - 1] == this;

        /// <summary>Starts at the item that had the focus last time, or at "first".</summary>
        public void Open(VisualElement first = null)
        {
            if (first != null)
            {
                remembered = first;
            }
            if (IsOpen)
            {
                return;
            }
            IsOpen = true;
            openedFrame = Time.frameCount;
            Stack.Add(this);
            screen.style.display = DisplayStyle.Flex;
            FocusCurrent();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            Remember();
            IsOpen = false;
            Stack.Remove(this);
            screen.style.display = DisplayStyle.None;
            Focused?.Blur();        // a hidden button would keep the focus and take the next press
            RefocusTop();
        }

        /// <summary>Gives the focus to the open menu on top, if there is one.</summary>
        public static void RefocusTop()
        {
            Stack.RemoveAll(menu => menu.screen.panel == null);     // its scene is gone
            if (Stack.Count > 0)
            {
                Stack[Stack.Count - 1].FocusCurrent();
            }
        }

        public void Focus(VisualElement item)
        {
            remembered = item;
            item.Focus();
            var around = item.GetFirstAncestorOfType<ScrollView>();
            if (around != list)
            {
                // what surrounds the list can take room away from it at any time: a longer message, another window
                list?.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnListChanged);
                list = around;
                list?.contentViewport.RegisterCallback<GeometryChangedEvent>(OnListChanged);
            }
            list?.ScrollTo(item);
        }

        private void OnListChanged(GeometryChangedEvent e) => ScrollToFocused();

        private void ScrollToFocused()
        {
            var focused = Focused;
            if (IsOpen && focused != null && screen.Contains(focused))
            {
                focused.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(focused);
            }
        }

        private void Remember()
        {
            var focused = Focused;
            if (focused != null && screen.Contains(focused))
            {
                remembered = focused;
            }
        }

        private void FocusCurrent()
        {
            Collect();
            if (items.Count > 0)
            {
                Focus(remembered != null && items.Contains(remembered) ? remembered : items[0]);
                screen.schedule.Execute(ScrollToFocused);       // a screen opened this frame has no sizes to scroll by yet
            }
        }

        private void Collect()
        {
            items.Clear();
            screen.Query(className: itemClass).ForEach(e =>
            {
                if (e.enabledInHierarchy && IsDisplayed(e))
                {
                    items.Add(e);
                }
            });
        }

        // The style we set, not the resolved one: a screen opened this frame has no resolved style yet.
        private bool IsDisplayed(VisualElement e)
        {
            for (; e != null && e != screen; e = e.parent)
            {
                if (e.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }

        private void OnMove(NavigationMoveEvent e)
        {
            e.StopPropagation();
            screen.focusController.IgnoreEvent(e);
            if (Time.frameCount - openedFrame <= 1)
            {
                return;     // Tab opened this menu and must not also move on in it
            }
            var focused = Focused;
            bool isSideways = e.direction == NavigationMoveEvent.Direction.Left || e.direction == NavigationMoveEvent.Direction.Right;
            if (isSideways && focused is SettingRow row)
            {
                row.Step(e.direction == NavigationMoveEvent.Direction.Right ? 1 : -1);
                return;
            }
            var next = rule?.Invoke(focused, e.direction);
            if (next != null)
            {
                Go(next);
                return;
            }
            Collect();
            if (items.Count == 0)
            {
                return;
            }
            bool isForward = e.direction == NavigationMoveEvent.Direction.Down || e.direction == NavigationMoveEvent.Direction.Right
                || e.direction == NavigationMoveEvent.Direction.Next;
            int at = items.IndexOf(focused);
            Go(items[at < 0 ? 0 : (at + (isForward ? 1 : -1) + items.Count) % items.Count]);
        }

        private void Go(VisualElement item)
        {
            Focus(item);
            Moved?.Invoke(item);
        }

        private void OnCancel(NavigationCancelEvent e)
        {
            e.StopPropagation();
            back();
        }

        /// <summary>The mouse moves the same focus as the keys, so only one thing is ever marked.</summary>
        private void OnPointerMove(PointerMoveEvent e)
        {
            if (e.deltaPosition.sqrMagnitude <= 0f)
            {
                return;
            }
            var over = e.target as VisualElement;
            while (over != null && over != screen && !over.ClassListContains(itemClass))
            {
                over = over.parent;
            }
            if (over != null && over != screen && over.enabledInHierarchy && Focused != over)
            {
                remembered = over;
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
            screen.schedule.Execute(() =>
            {
                if (IsOnTop && screen.focusController != null && screen.focusController.focusedElement == null)
                {
                    FocusCurrent();
                }
            });
        }
    }
}
