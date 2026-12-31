using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>One page of the backpack. The window around it has the tabs, the coins and the way out.</summary>
    public abstract class BackpackPage
    {
        protected BackpackPage(VisualElement root) => Root = root;

        public VisualElement Root { get; }

        /// <summary>The uppermost thing that can have the focus. Null when there is none.</summary>
        public abstract VisualElement Top { get; }

        /// <summary>Where the focus starts, and where it comes back to from below. Null when there is nothing to choose.</summary>
        public abstract VisualElement Current { get; }

        /// <summary>The big button beside Back. Null for a page that only shows things.</summary>
        public virtual Button Main => null;

        public abstract void Open();

        public virtual void Close() { }

        /// <summary>Called in every frame while it is open. Only looks whether something is different now.</summary>
        public virtual void Tick() { }

        /// <summary>Where the focus goes from here: up, down, left or right. Null when it leaves the page.</summary>
        public abstract VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused);
    }
}
