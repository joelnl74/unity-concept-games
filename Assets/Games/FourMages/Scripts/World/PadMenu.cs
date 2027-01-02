using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ConceptGames.FourMages
{
    /// <summary>Lets a controller walk through the shared menus, which were made for a mouse.</summary>
    public static class PadMenu
    {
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
            GameObject selected = events.currentSelectedGameObject;
            if (first != null && (selected == null || !selected.activeInHierarchy || PanelOf(selected.transform) != front))
            {
                events.SetSelectedGameObject(first.gameObject);
            }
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
