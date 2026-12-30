using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The time for one player: game time, so it stops in the pause menu and follows slow motion.</summary>
    public sealed class SoloDayTime : IDayTimeSource
    {
        public SoloDayTime(float hour, float speed)
        {
            Anchor = new DayAnchor(hour, Time.timeAsDouble, speed);
        }

        public double Now => Time.timeAsDouble;
        public DayAnchor Anchor { get; private set; }
        public bool CanChange => true;

        public void Change(DayAnchor anchor)
        {
            Anchor = anchor;
        }
    }
}
