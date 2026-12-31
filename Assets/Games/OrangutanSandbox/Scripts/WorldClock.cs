using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The clock of things that move by the time alone, such as the waves, the clouds and the boats under way. It starts at 0 when the
    /// town opens. In a shared town the window of the guest runs it with the host's, so that both see the same.
    /// </summary>
    public static partial class WorldClock
    {
        [AutoStaticsCleanup] private static float ahead;

        public static float Now => Time.time + ahead;

        /// <summary>From here on it shows this time.</summary>
        public static void Set(float now) => ahead = now - Time.time;

        public static void Reset() => Set(0f);
    }
}
