using System;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// One time line for everything the other window reports, so that its orangutan, its cart and what it throws are shown at the same
    /// moment. Reports carry the sender's clock in milliseconds, which starts over every 65 seconds. Plain C#, tested without a network.
    /// </summary>
    public sealed class PeerClock
    {
        private const double Around = 65.536;       // s
        private const double QuickPull = 0.25, SlowPull = 0.01;     // share of the difference per report
        private const double Slew = 0.05;           // s per s; quicker corrections of the time are seen as jerks
        private const double Restart = 0.3;         // s; further off than this it starts afresh

        private double behind;      // own clock minus sender clock, for the reports that travelled fastest
        private double shown;       // the same, but it only changes slowly
        private double last;

        public bool HasAny { get; private set; }
        /// <summary>Sender time of the newest report.</summary>
        public double Newest { get; private set; }

        public void Forget() => HasAny = false;

        /// <summary>A clock value of the sender on an endless time line.</summary>
        public double Unwrap(ushort clock)
        {
            return Unwrap(clock, Newest);
        }

        private double Unwrap(ushort clock, double near)
        {
            double at = clock * 0.001;
            return HasAny ? at + Math.Round((near - at) / Around) * Around : at;
        }

        /// <summary>A report came in. Returns when it was sent, on the sender's time line.</summary>
        public double Hear(ushort clock, double now)
        {
            // measured from what its clock should show by now: after a long silence the newest report is rounds behind
            double at = Unwrap(clock, now - behind), sample = now - at;
            if (!HasAny)
            {
                HasAny = true;
                Newest = at;
                behind = shown = sample;
                last = now;
                return at;
            }
            Newest = Math.Max(Newest, at);
            behind += (sample - behind) * (sample < behind ? QuickPull : SlowPull);
            return at;
        }

        /// <summary>The moment on the sender's time line that is shown at this moment here.</summary>
        public double PlayTime(double now, float delay)
        {
            double passed = Math.Min(Math.Max(now - last, 0.0), 0.1);
            last = Math.Max(last, now);
            double off = behind - shown;
            shown = Math.Abs(off) > Restart ? behind : shown + Math.Sign(off) * Math.Min(Math.Abs(off), Slew * passed);
            return now - shown - delay;
        }
    }
}
