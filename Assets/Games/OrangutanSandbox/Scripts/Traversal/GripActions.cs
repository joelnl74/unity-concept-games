using System;

namespace OrangutanSandbox
{
    /// <summary>What can be done on a hold once a hand is on it.</summary>
    [Flags]
    public enum GripActions
    {
        None = 0,
        Hang = 1,
        /// <summary>There is room below it for a free swing.</summary>
        Swing = 2,
        /// <summary>Hand over hand along the span.</summary>
        Shimmy = 4,
        /// <summary>Climb over it to a place to stand.</summary>
        Mantle = 8,
        /// <summary>There is a wall to put the feet on.</summary>
        Brace = 16,
    }
}
