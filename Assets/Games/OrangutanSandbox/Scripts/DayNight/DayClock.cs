using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The one clock of the town. Light, sky, lamps, sounds and people read the hour here and nowhere else. It holds nothing but
    /// the time, and gets that from a source that can be replaced: game time alone, the host's time with two players.
    /// </summary>
    public sealed class DayClock : MonoBehaviour
    {
        [Tooltip("Length of a day, starting hour and night speed.")]
        [SerializeField] private DayNightConfig config;

        private IDayTimeSource source;
        private float speedAfterHold = 1f;
        private bool wasNight;

        /// <summary>Day turned to night (true) or night to day (false). Also after a jump of the clock. Read IsNight once at the start.</summary>
        public event Action<bool> NightChanged;

        public DayNightConfig Config => config;
        /// <summary>0 up to 24.</summary>
        public float Hour => config.Cycle.HourAfter(Source.Anchor.Hour, Source.Now - Source.Anchor.At, Source.Anchor.Speed);
        /// <summary>0 by day, 1 at night, in between at dusk and dawn. For whoever behaves differently at night.</summary>
        public float NightAmount => config.NightAmount(Hour);
        public bool IsNight => NightAmount >= 0.5f;
        /// <summary>1 is the speed of the config, 0 stands still.</summary>
        public float Speed => Source.Anchor.Speed;
        public bool IsHeld => Speed == 0f;
        /// <summary>False for the guest of a shared game, who follows the host.</summary>
        public bool CanChange => Source.CanChange;

        private IDayTimeSource Source => source ??= new SoloDayTime(config.StartHour, 1f);

        private void Awake()
        {
            wasNight = IsNight;
        }

        private void Update()
        {
            bool isNight = IsNight;
            if (isNight != wasNight)
            {
                wasNight = isNight;
                NightChanged?.Invoke(isNight);
            }
        }

        public bool SetHour(float hour)
        {
            return Change(DayCycle.WrapHour(hour), Speed);
        }

        /// <summary>1 is the speed of the config. A held clock stays held and goes on at this speed when it is released.</summary>
        public bool SetSpeed(float speed)
        {
            speedAfterHold = Mathf.Max(0.001f, speed);
            return IsHeld ? CanChange : Change(Hour, speedAfterHold);
        }

        /// <summary>For missions and tests: from now on it stays this hour, until Release.</summary>
        public bool Hold(float hour)
        {
            RememberSpeed();
            return Change(DayCycle.WrapHour(hour), 0f);
        }

        /// <summary>Stops at the present hour, until Release.</summary>
        public bool Hold()
        {
            return Hold(Hour);
        }

        public bool Release()
        {
            return IsHeld ? Change(Hour, speedAfterHold) : CanChange;
        }

        /// <summary>From here on the time comes from somewhere else, for example from the host of a shared game.</summary>
        public void UseSource(IDayTimeSource other)
        {
            RememberSpeed();
            source = other;
        }

        /// <summary>Back to the time of this player alone. It goes on where it was.</summary>
        public void UseOwnTime()
        {
            RememberSpeed();
            source = new SoloDayTime(Hour, Speed);
        }

        private void RememberSpeed()
        {
            if (!IsHeld)
            {
                speedAfterHold = Speed;
            }
        }

        private bool Change(float hour, float speed)
        {
            if (!Source.CanChange)
            {
                return false;
            }
            Source.Change(new DayAnchor(hour, Source.Now, speed));
            return true;
        }
    }
}
