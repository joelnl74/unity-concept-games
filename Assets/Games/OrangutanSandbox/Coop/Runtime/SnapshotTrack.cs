using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Turns reports that arrive when they please into smooth movement a fixed moment in the past. Between two reports it follows
    /// the curve that has the right speed at both ends; past the last one it moves on for a short while and then waits.
    /// Plain C#, so that it can be tested without a network.
    /// </summary>
    public sealed class SnapshotTrack<T> where T : struct, ITimedMotion
    {
        private const int Size = 32;                // one second at 30 per second
        private const double Around = 65.536;       // the clock of a report starts over after this many seconds
        private const double QuickPull = 0.25, SlowPull = 0.01;     // share of the difference per report

        private readonly T[] reports = new T[Size];
        private readonly double[] times = new double[Size];
        private int newest = -1, count;
        private double behind;                      // own clock minus sender clock, for the reports that travelled fastest
        private double played = double.MinValue;

        public int Received { get; private set; }
        /// <summary>Came too late to be of use, or twice.</summary>
        public int Dropped { get; private set; }
        public bool HasAny => count > 0;
        /// <summary>Time on the sender's clock that is being shown.</summary>
        public double PlayTime => played;
        public double NewestTime => count > 0 ? times[newest] : 0.0;
        public T Newest => reports[newest];

        public bool Add(in T report, double now)
        {
            Received++;
            double at = report.Clock * 0.001;
            if (count > 0)
            {
                at = Unwrap(report.Clock);
                if (at <= times[newest])
                {
                    Dropped++;
                    return false;
                }
            }
            newest = (newest + 1) % Size;
            reports[newest] = report;
            times[newest] = at;
            count = Mathf.Min(count + 1, Size);
            double sample = now - at;
            behind = count == 1 ? sample : behind + (sample - behind) * (sample < behind ? QuickPull : SlowPull);
            return true;
        }

        /// <summary>A clock value of the sender on the same endless time line as the reports.</summary>
        public double Unwrap(ushort clock)
        {
            double at = clock * 0.001, near = NewestTime;
            return at + System.Math.Round((near - at) / Around) * Around;
        }

        /// <summary>
        /// Where it was "delay" seconds before the newest report that travelled as fast as the fastest. False when nothing arrived yet.
        /// From is the report that holds for everything that does not blend.
        /// </summary>
        public bool Sample(double now, float delay, float maxExtrapolation, float jumpDistance, out T from, out T to, out float blend, out Vector3 position)
        {
            from = to = default;
            blend = 0f;
            position = default;
            if (count == 0)
            {
                return false;
            }
            played = System.Math.Max(played, now - behind - delay);
            int i = newest;
            for (int n = 1; n < count && times[i] > played; n++)
            {
                i = (i + Size - 1) % Size;
            }
            from = to = reports[i];
            position = from.Position;
            if (times[i] > played)
            {
                return true;        // older than anything known
            }
            float past = (float)(played - times[i]);
            if (i == newest)
            {
                position += from.Velocity * Mathf.Min(past, maxExtrapolation);
                return true;
            }
            int next = (i + 1) % Size;
            float gap = (float)(times[next] - times[i]);
            to = reports[next];
            float explained = Mathf.Max(from.Velocity.magnitude, to.Velocity.magnitude) * gap;
            if ((to.Position - from.Position).magnitude > jumpDistance + explained)
            {
                to = from;          // put somewhere else: never slide there
                return true;
            }
            blend = past / gap;
            position = Curve(from.Position, from.Velocity * gap, to.Position, to.Velocity * gap, blend);
            return true;
        }

        private static Vector3 Curve(Vector3 a, Vector3 atA, Vector3 b, Vector3 atB, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + atA * (t3 - 2f * t2 + t) + b * (-2f * t3 + 3f * t2) + atB * (t3 - t2);
        }
    }
}
