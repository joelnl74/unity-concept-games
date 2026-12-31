using System.Collections.Generic;
using ConceptGames;

using Unity.Scripting.LifecycleManagement;
namespace OrangutanSandbox
{
    /// <summary>The time in the debug panel (F3): jump to an hour, stop it, let it run faster.</summary>
    internal static class DayDebug
    {
        [NoAutoStaticsCleanup]
        private static readonly (string Label, float Hour)[] Hours =
        {
            ("6:30", 6.5f), ("12:00", 12f), ("15:00", 15f), ("18:30", 18.5f), ("20:00", 20f), ("23:00", 23f)
        };
        private static readonly float[] Speeds = { 1f, 10f, 60f };

        public static void Add(List<DebugCommand> list, DayClock clock)
        {
            foreach (var (label, hour) in Hours)
            {
                list.Add(new DebugCommand("Time " + label, () => clock.SetHour(hour)));
            }
            list.Add(new DebugCommand("Time stop or go", () =>
            {
                if (clock.IsHeld)
                {
                    clock.Release();
                }
                else
                {
                    clock.Hold();
                }
            }));
            foreach (float speed in Speeds)
            {
                list.Add(new DebugCommand("Time speed x" + speed, () =>
                {
                    clock.SetSpeed(speed);
                    clock.Release();
                }));
            }
        }

        public static string Status(DayClock clock)
        {
            int minutes = (int)(clock.Hour * 60f);
            return "\nTime " + (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00") + (clock.IsHeld ? "   stopped" : "   x" + clock.Speed.ToString("0.#")) +
                (clock.CanChange ? "" : "   set by the host");
        }
    }
}
