using System;

namespace OrangutanSandbox
{
    /// <summary>Which hands may take a hold, or are free to do so.</summary>
    [Flags]
    public enum HandMask
    {
        None = 0,
        Left = 1,
        Right = 2,
        Both = Left | Right,
    }
}
