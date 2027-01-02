using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ConceptGames.FourMages
{
    /// <summary>Lets a controller walk through the shared menus, which were made for a mouse.</summary>
    public static class PadMenu
    {
        private static readonly List<Selectable> linked = new List<Selectable>();

        /// <summary>The shared menus listen to the old input, which knows no D-pad. Mouse and keyboard keep working.</summary>
        public static void Prepare()
        {
            EventSystem events = EventSystem.current;
            if (events != null && events.TryGetComponent(out StandaloneInputModule old))
            {
                Object.Destroy(old);
                events.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        /// <summary>
        /// Call every frame while a menu is open. Selects the highest button of the panel in front, unless
        /// something in that panel is selected already. The stick and the D-pad do the rest.
        /// </summary>
        public static void KeepSelection()
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return;
            }
            Selectable first = null;
            int front = -1;
            foreach (Selectable candidate in Selectable.allSelectablesArray)
            {
                int panel = PanelOf(candidate.transform);
                bool isHigher = first == null || candidate.transform.position.y > first.transform.position.y;
                if (candidate.IsInteractable() && (panel > front || (panel == front && isHigher)))
                {
                    first = candidate;
                    front = panel;
                }
            }
            if (first != null)
            {
                // Every time, because a button can come or go: not every class has a page with spells
                LinkColumn(FindIn(front));
            }
            GameObject selected = events.currentSelectedGameObject;
            if (first != null && (selected == null || !selected.activeInHierarchy || PanelOf(selected.transform) != front))
            {
                events.SetSelectedGameObject(first.gameObject);
            }
        }

        /// <summary>Up and down go to the next one of these. By itself Unity also finds the buttons of the menu behind.</summary>
        public static void LinkColumn(List<Selectable> column)
        {
            column.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            for (int i = 0; i < column.Count; i++)
            {
                column[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? column[i - 1] : null,
                    selectOnDown = i < column.Count - 1 ? column[i + 1] : null
                };
                if (!linked.Contains(column[i]))
                {
                    linked.Add(column[i]);
                }
            }
        }

        /// <summary>Call when the game closes. The other games share these buttons and get them back as they were.</summary>
        public static void Release()
        {
            foreach (Selectable each in linked)
            {
                if (each != null)
                {
                    each.navigation = Navigation.defaultNavigation;
                }
            }
            linked.Clear();
        }

        private static List<Selectable> FindIn(int panel)
        {
            var found = new List<Selectable>();
            foreach (Selectable candidate in Selectable.allSelectablesArray)
            {
                if (candidate.IsInteractable() && PanelOf(candidate.transform) == panel)
                {
                    found.Add(candidate);
                }
            }
            return found;
        }

        /// <summary>Panels lie in one canvas. The one with the highest number is in front.</summary>
        private static int PanelOf(Transform part)
        {
            while (part.parent != null && !part.parent.TryGetComponent(out Canvas _))
            {
                part = part.parent;
            }
            return part.GetSiblingIndex();
        }
    }
}
