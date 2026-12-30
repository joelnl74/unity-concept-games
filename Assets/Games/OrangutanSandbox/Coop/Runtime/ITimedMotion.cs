using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>One report of where something was. The clock is the sender's, in milliseconds, and starts over every 65 seconds.</summary>
    public interface ITimedMotion
    {
        ushort Clock { get; }
        Vector3 Position { get; }
        Vector3 Velocity { get; }
    }
}
