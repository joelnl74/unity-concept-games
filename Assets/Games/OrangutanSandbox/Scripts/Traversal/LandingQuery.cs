using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Questions about places to land, for the vault and for climbing over a lip. Only looks at colliders, moves nothing and
    /// makes no garbage. One question costs some 10 to 100 casts: ask once per press or per catch, not for every hold.
    /// </summary>
    public static class LandingQuery
    {
        private const float Lift = 0.06f;           // above the surface, so that standing on it does not count as touching it
        private const float Probe = 0.12f;          // steps in which the top is followed
        private const float FarEdge = 2.4f;         // a top longer than this is a floor
        private const float LipReach = 1.7f;        // how far behind a lip its roof may begin
        private const float Headroom = 2.2f;        // how far above a lip its roof may be
        private const int Storeys = 3;              // in which that is searched
        private const float MaxDrop = 3f;           // behind an obstacle
        private const float Runout = 1f;
        private const float CrouchHeight = 0.7f;
        private const float LevelNormal = 0.7f;     // normal.y of ground to stand on
        private const float WayOut = 0.4f;          // in front of the lip, where the middle of the hanging body goes up, m
        private const float WayRadius = 0.08f;      // of what has to fit through on the way over the lip, m
        private const float WayStep = 0.35f;        // between the heights at which the way in is looked at, m
        private const int WaySteps = 3;
        private const float RoundRadius = 0.25f;    // of a body that swings out round something over the lip, m
        private const float RoundStep = 0.2f;       // m
        private const float RoundMost = 1.5f;       // farther than this it does not swing out, m
        private const float EaveInside = RoundRadius + RoundStep;       // from the way up to safely over the eave, m
        private const float RoundBelow = 0.5f;      // under the hands, where the chest is while it swings out, m
        private const float SkyAbove = 15f;         // m
        private const float BesideLeast = 0.5f, BesideMost = 0.62f;     // to the side of the hands, past something as narrow as a beam, m

        /// <summary>Is there something low ahead, and what lies on and behind it? For the vault.</summary>
        /// <param name="feet">Where the orangutan stands.</param>
        /// <param name="direction">Where it is going; only the flat part is used.</param>
        /// <param name="ahead">How far to look, m.</param>
        /// <param name="lowest">Lower than this is a step, not an obstacle, m.</param>
        /// <param name="highest">Higher than this is a wall, m.</param>
        public static bool Ahead(Vector3 feet, Vector3 direction, float ahead, float lowest, float highest, BodySize body, out ObstacleInfo found, int mask = Layers.World)
        {
            found = default;
            Vector3 over = Flatten(direction);
            if (over == Vector3.zero)
            {
                return false;
            }
            float half = (highest - lowest) * 0.5f;
            Vector3 middle = feet + Vector3.up * (lowest + half);
            Vector3 size = new Vector3(body.Radius * 0.5f, half, 0.02f);
            if (!Physics.BoxCast(middle, size, over, out RaycastHit face, Quaternion.LookRotation(over), ahead, mask, QueryTriggerInteraction.Ignore)
                || face.normal.y > LevelNormal)
            {
                return false;
            }
            // the box may touch it off to the side; the edge that matters is straight ahead
            const float Inside = 0.05f;
            Vector3 above = feet + over * (Vector3.Dot(face.point - feet, over) + Inside) + Vector3.up * (highest + 0.3f);
            bool isWall = Physics.CheckSphere(above, 0.04f, mask, QueryTriggerInteraction.Ignore);
            if (isWall || !CastDown(above, highest + 0.3f - lowest, mask, out RaycastHit top))
            {
                return false;
            }
            found.Edge = top.point - over * Inside;
            found.Height = top.point.y - feet.y;
            Measure(ref found, over, top.normal.y, body, mask);
            return true;
        }

        /// <summary>Is there a place to stand above this lip? For climbing up from a ledge, a rail or the top of a climb surface.</summary>
        /// <param name="lip">Where the hands are.</param>
        /// <param name="inward">From the hanging body towards the roof; only the flat part is used.</param>
        public static bool Above(Vector3 lip, Vector3 inward, BodySize body, out ObstacleInfo found, int mask = Layers.World)
        {
            found = default;
            Vector3 over = Flatten(inward);
            if (over == Vector3.zero)
            {
                return false;
            }
            for (float distance = 0f; distance <= LipReach; distance += Probe)
            {
                // the lowest floor first: an awning or a balcony above it is another story
                for (int storey = 1; storey <= Storeys; storey++)
                {
                    float up = Headroom * storey / Storeys;
                    Vector3 from = lip + over * distance + Vector3.up * up;
                    if (Physics.CheckSphere(from, 0.04f, mask, QueryTriggerInteraction.Ignore)
                        || !CastDown(from, up + 0.15f, mask, out RaycastHit top) || top.normal.y < LevelNormal)
                    {
                        continue;
                    }
                    // the bar in the hand is thin and lies in front of the roof; the roof is what can be stood on
                    found.Edge = top.point;
                    found.Height = top.point.y - lip.y;
                    found.WayOut = Vector3.zero;
                    Measure(ref found, over, top.normal.y, body, mask);
                    if ((found.Top.IsFree || found.Behind.IsFree && found.IsPathClear) && IsWayOpen(lip, over, ref found, mask))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Up in front of the lip and in over it, as the body goes. A floor above the hands, or the wall of a closed house, is in the way
        /// even if there is a good place to stand behind it. Eaves that are narrower than the body hangs out are not, and neither is a rail.
        /// Round deeper eaves it swings out, and past the side of a beam that sticks out, but only on to something under the open sky.
        /// </summary>
        private static bool IsWayOpen(Vector3 lip, Vector3 over, ref ObstacleInfo found, int mask)
        {
            float rise = Mathf.Max(found.Edge.y - lip.y, 0f);
            Vector3 front = lip - over * WayOut;
            float inward = Vector3.Dot(found.Edge - lip, over);
            // straight up, or round what is in the way, or straight up all the same when it only brushes past it
            return !IsWayUp(front, rise, mask) && IsSkyOver(found, mask)
                    && (IsWayRound(lip, over, rise, inward, ref found, mask) || IsWayBeside(front, over, rise, ref found, mask))
                || !Physics.SphereCast(front, WayRadius, Vector3.up, out _, rise + WayStep, mask, QueryTriggerInteraction.Ignore) && IsWayIn(front, over, rise, WayOut + inward, mask);
        }

        /// <summary>For the whole body, from where the chest is.</summary>
        private static bool IsWayUp(Vector3 front, float rise, int mask)
        {
            return !Physics.SphereCast(front + Vector3.down * RoundBelow, RoundRadius, Vector3.up, out _, RoundBelow + rise + WayStep, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Out past what hangs over the lip, and up there. Sets how far that is.</summary>
        private static bool IsWayRound(Vector3 lip, Vector3 over, float rise, float inward, ref ObstacleInfo found, int mask)
        {
            Vector3 front = lip - over * WayOut;
            for (float far = WayOut + RoundStep; far <= RoundMost; far += RoundStep)
            {
                Vector3 round = lip - over * far;
                if (!IsWayTo(round, front, mask))
                {
                    return false;
                }
                if (IsWayUp(round, rise, mask))
                {
                    if (!IsWayIn(round, over, rise, far + inward, mask))
                    {
                        return false;
                    }
                    found.WayOut = -over * far;
                    Vector3 above = round + over * EaveInside + Vector3.up * (rise + WayStep);
                    bool isFound = Physics.Raycast(above, Vector3.down, out RaycastHit eave, rise + WayStep, mask, QueryTriggerInteraction.Ignore);
                    found.Eave = isFound ? eave.point : found.Edge;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Up beside a beam or an arm that sticks out over the hands, and on to it from there.</summary>
        private static bool IsWayBeside(Vector3 front, Vector3 over, float rise, ref ObstacleInfo found, int mask)
        {
            Vector3 across = Vector3.Cross(Vector3.up, over);
            for (int i = 0; i < 4; i++)
            {
                Vector3 round = front + across * ((i & 1) == 0 ? 1f : -1f) * (i < 2 ? BesideLeast : BesideMost);
                Vector3 way = Flatten(found.Edge - round);
                if (IsWayTo(round, front, mask) && IsWayUp(round, rise, mask) && IsWayIn(round, way, rise, Vector3.Dot(found.Edge - round, way), mask))
                {
                    found.WayOut = Vector3.ProjectOnPlane(round - front, Vector3.up) - over * WayOut;
                    found.Eave = found.Edge;
                    return true;
                }
            }
            return false;
        }

        /// <summary>From where it hangs to below the place where it goes up.</summary>
        private static bool IsWayTo(Vector3 round, Vector3 front, int mask)
        {
            Vector3 down = Vector3.down * RoundBelow;
            return !Physics.CheckSphere(round + down, RoundRadius, mask, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(front + down, round + down, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Looked at from above, because many roofs have no underside.</summary>
        private static bool IsSkyOver(in ObstacleInfo found, int mask)
        {
            Vector3 feet = found.Top.IsFree ? found.Top.Feet : found.Behind.Feet;
            return !Physics.Raycast(feet + Vector3.up * SkyAbove, Vector3.down, SkyAbove - 0.3f, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>One of these heights has to be free: a rail is no wall.</summary>
        private static bool IsWayIn(Vector3 front, Vector3 over, float rise, float inward, int mask)
        {
            for (int i = 1; i <= WaySteps; i++)
            {
                if (!Physics.SphereCast(front + Vector3.up * (rise + WayStep * i), WayRadius, over, out _, inward + WayRadius, mask, QueryTriggerInteraction.Ignore))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Finds the ground below a point and checks that the body can stand there, not on a rail or a narrow post.</summary>
        public static LandingSpot Stand(Vector3 above, Vector3 forward, float down, BodySize body, int mask = Layers.World)
        {
            LandingSpot spot = default;
            if (!CastDown(above, down, mask, out RaycastHit hit))
            {
                return spot;
            }
            spot.HasGround = true;
            spot.Feet = hit.point;
            spot.Normal = hit.normal;
            Vector3 across = forward * (body.Radius * 0.6f);
            spot.IsFree = hit.normal.y >= LevelNormal
                && IsLevel(above + across, down, hit.point.y, mask)
                && IsLevel(above - across, down, hit.point.y, mask)
                && Fits(hit.point, body, hit.normal.y, mask);
            return spot;
        }

        /// <summary>Whether the body fits with its feet here, inside the play area.</summary>
        public static bool Fits(Vector3 feet, BodySize body, int mask = Layers.World)
        {
            return Fits(feet, body, 1f, mask);
        }

        /// <summary>The same on a slope. The round end of the body stands higher there: it touches the slope beside its feet.</summary>
        private static bool Fits(Vector3 feet, BodySize body, float normalY, int mask)
        {
            float lift = Mathf.Max(Lift, body.Radius / Mathf.Max(normalY, 0.5f) - body.Radius + 0.02f);
            Vector3 low = feet + Vector3.up * (body.Radius + lift);
            return !Physics.CheckCapsule(low, HighEnd(feet, body, lift), body.Radius, mask | (1 << Layers.PlayArea), QueryTriggerInteraction.Ignore);
        }

        private static void Measure(ref ObstacleInfo found, Vector3 over, float edgeNormalY, BodySize body, int mask)
        {
            float radius = body.Radius;
            // on a steep roof the place to stand lies higher than the edge
            float rise = edgeNormalY > 0.9f || edgeNormalY < LevelNormal ? 0f : Mathf.Sqrt(1f - edgeNormalY * edgeNormalY) / edgeNormalY * (1.6f * radius + 0.05f);
            found.Over = over;
            found.Thickness = ThicknessOf(found.Edge, over, mask);
            found.Top = Stand(found.Edge + over * (radius + 0.05f) + Vector3.up * (0.4f + rise), over, 0.7f + rise, body, mask);
            found.Behind = default;
            found.IsPathClear = found.IsExitClear = false;
            if (!float.IsInfinity(found.Thickness))
            {
                found.Behind = Stand(found.Edge + over * (found.Thickness + radius + 0.15f) + Vector3.up * 0.1f, over, MaxDrop, body, mask);
                const float Half = CrouchHeight * 0.5f;
                Vector3 start = found.Edge + Vector3.up * (Lift + Half) - over * (radius + 0.1f);
                found.IsPathClear = !Physics.CheckSphere(start, Half, mask, QueryTriggerInteraction.Ignore)
                    && !Physics.SphereCast(start, Half, over, out _, found.Thickness + 2f * radius + 0.25f, mask, QueryTriggerInteraction.Ignore);
            }
            LandingSpot exit = found.Behind.IsFree ? found.Behind : found.Top;
            if (exit.IsFree)
            {
                const float Step = 0.12f;       // a kerb is no obstacle
                Vector3 low = exit.Feet + Vector3.up * (radius + Step);
                found.IsExitClear = !Physics.CapsuleCast(low, HighEnd(exit.Feet, body, Step), radius, over, out RaycastHit wall, Runout, mask, QueryTriggerInteraction.Ignore)
                    || wall.normal.y > LevelNormal;
            }
        }

        private static float ThicknessOf(Vector3 edge, Vector3 over, int mask)
        {
            for (float distance = Probe; distance <= FarEdge; distance += Probe)
            {
                if (CastDown(edge + over * distance + Vector3.up * 0.3f, 0.45f, mask, out _))
                {
                    continue;
                }
                // it ended in the last step: look back at the far side for the exact spot
                Vector3 behind = edge + over * distance + Vector3.down * 0.03f;
                return Physics.Raycast(behind, -over, out RaycastHit side, Probe * 1.5f, mask, QueryTriggerInteraction.Ignore)
                    ? distance - side.distance : distance - Probe * 0.5f;
            }
            return float.PositiveInfinity;
        }

        private static Vector3 HighEnd(Vector3 feet, BodySize body, float lift)
        {
            return feet + Vector3.up * (Mathf.Max(body.Height, 2f * body.Radius) - body.Radius + lift);
        }

        private static Vector3 Flatten(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude < 1e-6f ? Vector3.zero : direction.normalized;
        }

        private static bool CastDown(Vector3 from, float distance, int mask, out RaycastHit hit)
        {
            return Physics.Raycast(from, Vector3.down, out hit, distance, mask, QueryTriggerInteraction.Ignore);
        }

        private static bool IsLevel(Vector3 from, float down, float y, int mask)
        {
            return CastDown(from, down, mask, out RaycastHit hit) && Mathf.Abs(hit.point.y - y) < 0.25f;
        }
    }
}
