using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Whether something low ahead can be vaulted. LandingQuery finds the near edge and the place behind it; this adds what grows
    /// or stands on top, such as the flowers in a planter, and whether the fall on the far side ends on ground. Moves nothing.
    /// </summary>
    public static class VaultQuery
    {
        private const float Step = 0.12f;       // m, between looks at the top
        private const float Ball = 0.32f;       // m, the tucked body
        private const float Air = 0.06f;        // m, left between the two
        private const float Narrow = 0.25f;     // m, the body on its way down
        private const float DeepDrop = 2.8f;    // m, below the feet before it
        private const float LowestGround = -1.2f;       // m, over the bay it stays a jump

        /// <param name="ahead">m.</param>
        /// <param name="speed">Over the obstacle, m/s.</param>
        /// <param name="gravity">m/s2.</param>
        /// <param name="crest">Height of the highest spot on the way over it, m above the feet.</param>
        public static bool Find(Vector3 feet, Vector3 direction, float ahead, float speed, float gravity, BodySize body, ClimbConfig config, out ObstacleInfo found, out float crest)
        {
            crest = 0f;
            Vector2 range = config.VaultHeight;
            if (!LandingQuery.Ahead(feet, direction, ahead, range.x, range.y, body, out found) || found.Behind.IsFree && !found.IsExitClear || float.IsInfinity(found.Thickness))
            {
                return false;
            }
            crest = found.Height;
            float top = range.y + 0.05f;
            for (float along = Step * 0.5f; along < found.Thickness; along += Step)
            {
                Vector3 from = found.Edge + found.Over * along;
                from.y = feet.y + top;
                if (Physics.CheckSphere(from, 0.04f, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    return false;       // higher than it can get over
                }
                if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, top, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    crest = Mathf.Max(crest, hit.point.y - feet.y);
                }
            }
            Vector3 start = found.Edge - found.Over * (body.Radius + 0.1f);
            start.y = feet.y + crest + Ball + Air;
            float far = found.Thickness + 2f * body.Radius + 0.25f;
            return !Physics.CheckSphere(start, Ball, Layers.Closed, QueryTriggerInteraction.Ignore)
                && !Physics.SphereCast(start, Ball, found.Over, out _, far, Layers.Closed, QueryTriggerInteraction.Ignore)
                && (found.Behind.IsFree && IsGroundWhereItLands(feet, found, crest + config.VaultClearance, speed, gravity, config.VaultDrop)
                    || IsFlightClear(feet, found, crest + config.VaultClearance, speed, gravity, body));
        }

        /// <summary>
        /// Right behind it is no place to stand, such as the round stones on top of a bank. That does not matter to somebody who flies
        /// over them, as long as the flight ends on good ground. It does need all of its speed for that.
        /// </summary>
        private static bool IsFlightClear(Vector3 feet, in ObstacleInfo found, float up, float speed, float gravity, BodySize body)
        {
            Vector3 far = found.Edge + found.Over * found.Thickness;
            far.y = feet.y + up;
            // further down it lands further away, where the ground may be lower again
            LandingSpot spot = default;
            float fall = up;
            for (int i = 0; i < 3; i++)
            {
                spot = LandingQuery.Stand(far + found.Over * (speed * Mathf.Sqrt(2f * fall / gravity)), found.Over, up + DeepDrop, body);
                if (!spot.IsFree)
                {
                    return false;
                }
                fall = far.y - spot.Feet.y;
            }
            // the straight line lies below the arc, so what clears the line clears the arc
            Vector3 lift = Vector3.up * (Narrow + Air), way = spot.Feet - far;
            return spot.Feet.y > LowestGround && !Physics.SphereCast(far + lift, Narrow, way.normalized, out _, way.magnitude, Layers.Closed, QueryTriggerInteraction.Ignore);
        }

        private static bool IsGroundWhereItLands(Vector3 feet, in ObstacleInfo found, float up, float speed, float gravity, float drop)
        {
            float seconds = Mathf.Sqrt(2f * up / gravity);
            Vector3 there = found.Edge + found.Over * (found.Thickness + speed * seconds);
            there.y = feet.y + up;
            return Physics.Raycast(there, Vector3.down, up + drop, Layers.Everything, QueryTriggerInteraction.Ignore);
        }
    }
}
