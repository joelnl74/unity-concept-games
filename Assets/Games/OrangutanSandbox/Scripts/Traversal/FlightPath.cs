using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The flight from one hold to the next: it leaves with the speed the hand had and arrives with the speed the swing can take,
    /// as high and in the same time as a thrown body. Pure functions, asked again in every physics step, so it also reaches a
    /// hold that moves.
    /// </summary>
    public static class FlightPath
    {
        /// <summary>How far the flight has to bulge upwards to get half way as high as an arc with this gravity, m.</summary>
        public static float Rise(float gravity, float seconds, Vector3 start, Vector3 arrival)
        {
            return Mathf.Max(0f, seconds * (gravity * seconds - start.y + arrival.y) / 8f);
        }

        /// <summary>Velocity for the next step of dt seconds, m/s.</summary>
        /// <param name="to">What is left to go, m.</param>
        /// <param name="now">Velocity in the last step.</param>
        /// <param name="arrival">Velocity it should have at the end.</param>
        /// <param name="left">Seconds left, of all of them.</param>
        /// <param name="rise">See Rise.</param>
        public static Vector3 Velocity(Vector3 to, Vector3 now, Vector3 arrival, float left, float all, float rise, float dt)
        {
            if (left < 1.5f * dt)
            {
                return to / dt;
            }
            // the smoothest curve between two places and two velocities, with a hump on top that begins and ends level
            float done = Mathf.Max(0f, all - left);
            Vector3 chord = to + Vector3.up * Hump(done, all, rise), start = now - Vector3.up * HumpSpeed(Mathf.Max(0f, done - 0.5f * dt), all, rise);
            Vector3 pull = (chord * 6f / left - start * 4f - arrival * 2f) / left;
            start += pull * (0.5f * dt);        // a body moves in steps, so its velocity is the one of half a step ago
            float h = dt / left, h2 = h * h, h3 = h2 * h;
            Vector3 moved = start * (left * (h - 2f * h2 + h3)) + chord * (3f * h2 - 2f * h3) + arrival * (left * (h3 - h2));
            moved += Vector3.up * (Hump(done + dt, all, rise) - Hump(done, all, rise));
            return moved / dt;
        }

        /// <summary>The pull it needs at the end to arrive like that, m/s2. Against the arrival it has to brake, along with it to speed up.</summary>
        public static Vector3 PullAtEnd(Vector3 to, Vector3 now, Vector3 arrival, float left)
        {
            return ((now + arrival * 2f) * 2f - to * (6f / left)) / left;
        }

        private static float Hump(float at, float all, float rise)
        {
            float s = Mathf.Clamp01(at / all), side = s * (1f - s);
            return 16f * rise * side * side;
        }

        private static float HumpSpeed(float at, float all, float rise)
        {
            float s = Mathf.Clamp01(at / all);
            return 32f * rise / all * s * (1f - s) * (1f - 2f * s);
        }
    }
}
