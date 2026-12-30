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
        private const double RestGap = 0.3, StartTime = 0.1;        // s
        private const float RestSpeed = 0.1f;       // m/s

        private readonly T[] reports = new T[Size];
        private readonly double[] times = new double[Size];
        private readonly PeerClock clock;
        private int newest = -1, count;
        private double played = double.MinValue;

        /// <summary>Things from the same sender should share a clock, or each is shown at a slightly different moment.</summary>
        public SnapshotTrack(PeerClock clock = null) => this.clock = clock ?? new PeerClock();

        public int Received { get; private set; }
        /// <summary>Came too late to be of use, or twice.</summary>
        public int Dropped { get; private set; }
        public bool HasAny => count > 0;
        /// <summary>Time on the sender's clock that is being shown.</summary>
        public double PlayTime => played;
        public double NewestTime => count > 0 ? times[newest] : 0.0;
        public T Newest => reports[newest];
        public PeerClock Clock => clock;

        /// <summary>Whether there is a report from between these two moments.</summary>
        public bool HasReport(double after, double until)
        {
            for (int n = 0, i = newest; n < count && times[i] > after; n++, i = (i + Size - 1) % Size)
            {
                if (times[i] <= until)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>For a new sender as well, whose clock may be far behind the one before.</summary>
        public void Clear()
        {
            count = 0;
            played = double.MinValue;
        }

        public bool Add(in T report, double now) => AddAt(report, clock.Hear(report.Clock, now));

        /// <summary>For one of several reports in a message whose time the clock has heard already.</summary>
        public bool AddAt(in T report, double at)
        {
            Received++;
            if (count > 0 && at <= times[newest])
            {
                Dropped++;
                return false;
            }
            newest = (newest + 1) % Size;
            reports[newest] = report;
            times[newest] = at;
            count = Mathf.Min(count + 1, Size);
            return true;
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
            played = System.Math.Max(played, clock.PlayTime(now, delay));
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
            if (gap > RestGap && from.Velocity.sqrMagnitude < RestSpeed * RestSpeed)
            {
                // nothing is sent while it rests, so it stood there until shortly before it was heard of again
                past -= gap - (float)StartTime;
                gap = (float)StartTime;
                if (past <= 0f)
                {
                    to = from;
                    return true;
                }
            }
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
