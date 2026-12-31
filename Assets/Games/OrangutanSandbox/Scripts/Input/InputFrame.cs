using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Everything one player asked for in one frame, whatever device it came from. Presses are true for one frame only, so
    /// act on them in Update and never in FixedUpdate. The default value is a player who touches nothing.
    /// </summary>
    public struct InputFrame
    {
        /// <summary>Length 0 to 1: x right, y ahead, as seen by the camera.</summary>
        public Vector2 Move;

        /// <summary>How far to turn the view in this frame, degrees: x right, y up. Already scaled by time where that is needed.</summary>
        public Vector2 Look;

        /// <summary>The player turns the view, however slowly, so nothing else may.</summary>
        public bool IsLooking;

        public ButtonInput Traverse;
        public bool Drop;
        public bool Interact;
        public bool CallCart;
        public ButtonInput Use;

        /// <summary>Raises a camera in hand, or lowers it again.</summary>
        public bool Aim;
        public bool TurnCamera;

        /// <summary>In the cart: 1 full ahead, -1 full back.</summary>
        public float Throttle;

        /// <summary>In the cart: -1 left, 1 right.</summary>
        public float Steer;

        public bool Handbrake;

        /// <summary>Blow or throw while driving. A controller has another button for it there.</summary>
        public ButtonInput CartUse;

        public bool Pause;
        public bool Debug;

        /// <summary>Opens the backpack and closes it again. In a menu only while that key means nothing else there.</summary>
        public bool Backpack;

        /// <summary>In a menu: 1 next page, -1 previous page.</summary>
        public int Page;
    }
}
