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

        /// <param name="ahead">m.</param>
        /// <param name="speed">Over the obstacle, m/s.</param>
        /// <param name="gravity">m/s2.</param>
        /// <param name="crest">Height of the highest spot on the way over it, m above the feet.</param>
        public static bool Find(Vector3 feet, Vector3 direction, float ahead, float speed, float gravity, BodySize body, ClimbConfig config, out ObstacleInfo found, out float crest)
        {
            crest = 0f;
            Vector2 range = config.VaultHeight;
            if (!LandingQuery.Ahead(feet, direction, ahead, range.x, range.y, body, out found) || !found.Behind.IsFree || !found.IsExitClear)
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
                && IsGroundWhereItLands(feet, found, crest + config.VaultClearance, speed, gravity, config.VaultDrop);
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
