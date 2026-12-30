using System;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// How far the time of this frame is behind the real time, beyond the usual. Unity's time stands still within a frame, so when the
    /// computer was held up, what came in meanwhile seems to arrive before it was sent. Plain C#, tested without a network.
    /// </summary>
    public sealed class FrameLag
    {
        private const double Rise = 0.02;       // s per s; a difference that stays is the usual one after a while

        private double usual, last;
        private bool hasAny;

        public double At(double real, double frame)
        {
            double behind = real - frame;
            usual = hasAny ? Math.Min(behind, usual + Rise * Math.Min(Math.Max(frame - last, 0.0), 1.0)) : behind;
            last = frame;
            hasAny = true;
            return behind - usual;
        }
    }
}
