using System;

namespace OrangutanSandbox
{
    /// <summary>Places on the orangutan that something worn lies over. It does not scratch itself through a hat or a cape.</summary>
    [Flags]
    public enum BodyCover
    {
        None = 0,
        /// <summary>The top of its head: any hat.</summary>
        Crown = 1,
        /// <summary>What it sits on: a cape.</summary>
        Seat = 2,
    }
}
