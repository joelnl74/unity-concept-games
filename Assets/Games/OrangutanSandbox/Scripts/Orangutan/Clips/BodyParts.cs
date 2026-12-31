using System;

namespace OrangutanSandbox
{
    /// <summary>Which parts of the orangutan a clip moves. Its feet always stay where the gait puts them.</summary>
    [Flags]
    public enum BodyParts
    {
        None = 0,
        /// <summary>Hips, back and belly.</summary>
        Torso = 1,
        Head = 2,
        LeftArm = 4,
        RightArm = 8,
    }
}
