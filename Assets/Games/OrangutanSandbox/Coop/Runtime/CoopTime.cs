using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>The clock of this window: running on while paused, and evenly in physics steps too.</summary>
    public static partial class CoopTime
    {
        [AutoStaticsCleanup] private static double ahead;        // of the game time. Seen anew whenever a message or a picture asks for the time

        [AutoStaticsCleanup] private static FrameLag lag = new FrameLag();

        /// <summary>The other window. Its orangutan, cart, props and townspeople share it, so that all are shown at the same moment.</summary>
        [NoAutoStaticsCleanup]
        public static PeerClock Partner { get; } = new PeerClock();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            Partner.Forget();
        }

        public static double Now
        {
            get
            {
                if (Time.inFixedTimeStep)
                {
                    return Time.fixedTimeAsDouble + ahead;
                }
                ahead = Time.unscaledTimeAsDouble - Time.timeAsDouble;
                return Time.unscaledTimeAsDouble;
            }
        }

        /// <summary>
        /// When something came in. After a long frame this is later than Now, or the clock of the other window would seem to be ahead and
        /// everything of theirs would be shown too early for seconds.
        /// </summary>
        public static double Heard => Now + lag.At(Time.realtimeSinceStartupAsDouble, Time.unscaledTimeAsDouble);

        /// <summary>
        /// For the target of something that is moved by speed. It is set after the bodies took their speed for this step, so they
        /// reach it at the end of the next one.
        /// </summary>
        public static double NextStep => Time.fixedTimeAsDouble + ahead + 2.0 * Time.fixedDeltaTime;

        /// <summary>What a report carries. Starts over every 65 seconds.</summary>
        public static ushort Clock => (ushort)((ulong)(Time.unscaledTimeAsDouble * 1000.0) & ushort.MaxValue);
    }
}
