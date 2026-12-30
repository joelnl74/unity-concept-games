using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the hour follows from the seconds that have passed. The night may go by faster than the day, so an hour does not
    /// always last equally long. Only arithmetic: the solo clock, the shared clock of two players and the tests all use it.
    /// </summary>
    public readonly struct DayCycle
    {
        public const float HoursPerDay = 24f;

        private readonly double nightTo;
        private readonly double dayHours;
        private readonly double secondsPerDayHour;
        private readonly double secondsPerNightHour;

        /// <param name="secondsPerDay">Real seconds for the whole 24 hours.</param>
        /// <param name="nightFrom">Hour at which the night speed begins.</param>
        /// <param name="nightTo">Hour at which it ends.</param>
        /// <param name="nightRate">2 lets the night pass twice as fast as the day.</param>
        public DayCycle(float secondsPerDay, float nightFrom, float nightTo, float nightRate)
        {
            this.nightTo = nightTo;
            dayHours = Wrap((double)nightFrom - nightTo, HoursPerDay);
            double nightHours = HoursPerDay - dayHours;
            SecondsPerDay = secondsPerDay;
            secondsPerDayHour = secondsPerDay / (dayHours + nightHours / nightRate);
            secondsPerNightHour = secondsPerDayHour / nightRate;
        }

        public double SecondsPerDay { get; }

        /// <summary>The hour, 0 up to 24, this many real seconds after another hour.</summary>
        public float HourAfter(float hour, double seconds, float speed)
        {
            double passed = SecondsSinceMorning(hour) + seconds * speed;
            return HourAt(Wrap(passed, SecondsPerDay));
        }

        /// <summary>Real seconds from one hour to the next time it is the other one.</summary>
        public double SecondsBetween(float from, float to)
        {
            return Wrap(SecondsSinceMorning(to) - SecondsSinceMorning(from), SecondsPerDay);
        }

        /// <summary>The shortest way from one hour to another, -12 to 12.</summary>
        public static float Gap(float from, float to)
        {
            return (float)(Wrap((double)to - from + 12.0, HoursPerDay) - 12.0);
        }

        public static float WrapHour(float hour)
        {
            float wrapped = (float)Wrap(hour, HoursPerDay);
            return wrapped >= HoursPerDay ? 0f : wrapped;
        }

        private double SecondsSinceMorning(float hour)
        {
            double hours = Wrap(hour - nightTo, HoursPerDay);
            return hours <= dayHours ? hours * secondsPerDayHour : dayHours * secondsPerDayHour + (hours - dayHours) * secondsPerNightHour;
        }

        private float HourAt(double seconds)
        {
            double day = dayHours * secondsPerDayHour;
            double hours = seconds <= day ? seconds / secondsPerDayHour : dayHours + (seconds - day) / secondsPerNightHour;
            return WrapHour((float)(nightTo + hours));
        }

        private static double Wrap(double value, double length)
        {
            return value - Math.Floor(value / length) * length;
        }
    }
}
