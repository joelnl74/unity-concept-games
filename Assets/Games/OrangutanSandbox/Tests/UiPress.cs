using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The events UI Toolkit makes from a keyboard or controller, sent by hand to whatever has the focus.</summary>
    public static class UiPress
    {
        public static void Move(VisualElement root, NavigationMoveEvent.Direction direction)
        {
            using var e = NavigationMoveEvent.GetPooled(direction);
            Send(Focused(root), e);
        }

        public static void Submit(VisualElement at)
        {
            using var e = NavigationSubmitEvent.GetPooled();
            Send(at, e);
        }

        public static void Cancel(VisualElement root)
        {
            using var e = NavigationCancelEvent.GetPooled();
            Send(Focused(root), e);
        }

        public static VisualElement Focused(VisualElement root) => root.focusController.focusedElement as VisualElement;

        static void Send(VisualElement at, EventBase e)
        {
            e.target = at;
            at.SendEvent(e);
        }
    }
}
