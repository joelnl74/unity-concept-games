using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Feels for walls with casts against the real collision of the town. The body is an upright line with a fixed distance to
    /// whatever is around it, like a capsule rolling over the wall; that alone takes it round corners, over sills and along trunks.
    /// No garbage. One instance per orangutan, because it remembers what it hit last.
    /// </summary>
    public sealed class WallProbe
    {
        private const float Thick = 0.09f;          // m, radius of a cast. Bridges cracks between planks
        private const float Low = -0.12f, High = 0.34f;     // m, ends of the body line from its middle
        private const float Body = 0.17f;           // m, radius of what never goes into anything
        private const float Rolled = 0.13f;         // m, behind the front of an awning: past the roll along its edge, which is round on top
        private const float Closer = 1.06f;         // times the usual distance, inside which things beside, above and below count
        private const float LimbIn = 0.32f;         // m, how far a hand or foot follows a step back in the wall
        private const int Sharp = 6;                // how much more the nearest counts

        private readonly ClimbConfig config;
        private Collider lastAsked;
        private bool lastAnswer;
        private Vector3 sum;
        private float gap;

        public WallProbe(ClimbConfig config)
        {
            this.config = config;
        }

        /// <summary>Casts since somebody set this to zero.</summary>
        public int Casts { get; set; }

        /// <summary>Everything is, unless it is marked, or it is a surface that is broken or folded away.</summary>
        public bool IsClimbable(Collider collider)
        {
            if (collider == lastAsked && lastAsked is not null)
            {
                return lastAnswer && collider != null;
            }
            lastAsked = collider;
            lastAnswer = collider != null && collider.GetComponentInParent<NotClimbable>() == null;
            if (lastAnswer)
            {
                ClimbSurface surface = collider.GetComponentInParent<ClimbSurface>();
                lastAnswer = surface == null || surface.IsUsable;
            }
            return lastAnswer;
        }

        /// <summary>Hands can take its edges, even when the rest of it cannot be climbed.</summary>
        private static bool HasEdges(Collider collider)
        {
            NotClimbable mark = collider.GetComponentInParent<NotClimbable>();
            return mark == null || mark.HasEdges;
        }

        /// <summary>Steep enough to climb instead of walk, and not hanging over too far.</summary>
        public bool IsSteep(Vector3 normal) => normal.y < config.FlattestWall && normal.y > -config.MostOverhang;

        // ------------------------------------------------------------------ the body on the wall
        /// <summary>Feels all around a body here. towards is the flat way to the wall it was on, reach how far that may be now, m.</summary>
        public WallFeel Feel(Vector3 centre, Vector3 towards, float reach)
        {
            gap = config.BodyGap;
            sum = Vector3.zero;
            WallFeel feel = new WallFeel { Nearest = float.PositiveInfinity, Distance = float.PositiveInfinity, Ahead = float.PositiveInfinity, Ceiling = float.PositiveInfinity };
            Vector3 up = Vector3.up, side = Vector3.Cross(up, towards), top = centre + up * High, foot = centre + up * Low;
            const float Slant = 0.7071f;
            float near = gap * Closer;
            Look(ref feel, centre, centre, towards, reach, true, false);
            Look(ref feel, centre, top, towards, reach, true, false);
            Look(ref feel, centre, foot, towards, reach, true, false);
            Look(ref feel, centre, centre, (towards + side) * Slant, reach * 1.2f, false, false);
            Look(ref feel, centre, centre, (towards - side) * Slant, reach * 1.2f, false, false);
            Look(ref feel, centre, top, (towards + up) * Slant, reach, false, false);
            Look(ref feel, centre, foot, (towards - up) * Slant, reach, false, false);
            Look(ref feel, centre, centre, side, near, false, true);
            Look(ref feel, centre, centre, -side, near, false, true);
            Look(ref feel, centre, top, up, near + 0.1f, false, true);
            Look(ref feel, centre, foot, -up, near, false, true);
            if (feel.Holds)
            {
                Vector3 to = feel.Point - OnBody(centre, feel.Point);
                feel.Normal = sum.sqrMagnitude > 1e-8f ? sum.normalized : -to.normalized;
            }
            return feel;
        }

        private void Look(ref WallFeel feel, Vector3 centre, Vector3 from, Vector3 way, float far, bool isAhead, bool isOnlyNear)
        {
            Casts++;
            if (!Physics.SphereCast(from, Thick, way, out RaycastHit hit, far, Layers.World, QueryTriggerInteraction.Ignore))
            {
                return;
            }
            Vector3 away = OnBody(centre, hit.point) - hit.point;
            float distance = Mathf.Max(away.magnitude, 0.02f);
            away /= distance;
            bool isSteep = IsSteep(hit.normal);
            if (hit.normal.y < -config.MostOverhang)
            {
                float over = hit.point.y - centre.y - High;
                if (way.y > 0.9f)
                {
                    feel.Ceiling = over;
                }
                else if (over > -0.05f)
                {
                    feel.IsUnder = true;
                }
            }
            if (isAhead && isSteep)
            {
                feel.Ahead = Mathf.Min(feel.Ahead, Vector3.Dot(hit.point - centre, way));
            }
            if (distance < feel.Nearest)
            {
                feel.Nearest = distance;
                feel.Away = away;
            }
            if (isSteep && distance < feel.Distance && IsClimbable(hit.collider))
            {
                feel.Holds = true;
                feel.Distance = distance;
                feel.Point = hit.point;
                feel.FromPoint = away;
                feel.Collider = hit.collider;
            }
            if ((isOnlyNear || !isSteep) && distance > gap * Closer)
            {
                return;
            }
            float close = gap / Mathf.Max(distance, 0.05f), weight = close;
            for (int i = 1; i < Sharp; i++)
            {
                weight *= close;
            }
            sum += away * Mathf.Min(weight, 200f);
        }

        /// <summary>The spot on the middle line of the body that is closest to this one.</summary>
        private static Vector3 OnBody(Vector3 centre, Vector3 point)
        {
            return centre + Vector3.up * Mathf.Clamp(point.y - centre.y, Low, High);
        }

        /// <summary>The body fits here, inside the play area.</summary>
        public bool IsFree(Vector3 centre)
        {
            Casts++;
            return !Physics.CheckCapsule(centre + Vector3.up * Low, centre + Vector3.up * High, Body, Layers.Closed, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Nothing is between these two places, however fast it went from one to the other.</summary>
        public bool IsOpen(Vector3 from, Vector3 to)
        {
            Casts++;
            return !Physics.Linecast(from, to, Layers.Closed, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Whether what hangs over the body is narrow enough to climb round on the outside.</summary>
        public bool IsWayRound(Vector3 centre, Vector3 towards, float ceiling)
        {
            Vector3 from = centre + Vector3.up * (High - 0.1f), beside = -towards * config.StepOut;
            Casts += 2;
            return !Physics.SphereCast(from, Body * 0.8f, -towards, out _, config.StepOut, Layers.World, QueryTriggerInteraction.Ignore)
                && !Physics.SphereCast(from + beside, Body, Vector3.up, out _, Mathf.Max(ceiling, 0f) + 0.55f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        /// <summary>How far to one side the way up is free, m, right is positive. 0 when it is not within that distance.</summary>
        public float FindWayAside(Vector3 centre, Vector3 along, float farthest)
        {
            const float Step = 0.2f;
            for (float far = Step; far < farthest + 0.01f; far += Step)
            {
                for (int side = 1; side > -2; side -= 2)
                {
                    Vector3 from = centre + Vector3.up * (High - 0.1f);
                    Casts += 2;
                    if (!Physics.SphereCast(from, Body, along * side, out _, far, Layers.World, QueryTriggerInteraction.Ignore)
                        && !Physics.SphereCast(from + along * (side * far), Body + 0.08f, Vector3.up, out _, config.BodyGap + 0.6f, Layers.World, QueryTriggerInteraction.Ignore))
                    {
                        return side * (far + 0.08f);
                    }
                }
            }
            return 0f;
        }

        // ------------------------------------------------------------------ edges
        /// <summary>The top edge of the wall, when the hands of a body here are on it.</summary>
        /// <param name="ahead">Flat distance to the wall, m.</param>
        /// <param name="goesOn">The wall goes on above it, as over a window sill.</param>
        public bool FindEdge(Vector3 centre, Vector3 towards, float ahead, out Vector3 edge, out bool goesOn)
        {
            edge = default;
            goesOn = false;
            if (float.IsInfinity(ahead))
            {
                return false;
            }
            const float Over = 0.05f, In = 0.10f;
            Vector3 from = centre + Vector3.up * (config.TopRoom + Over);
            float far = ahead + config.StepIn;
            Casts++;
            if (Physics.Raycast(from, towards, out RaycastHit wall, far, Layers.World, QueryTriggerInteraction.Ignore))
            {
                if (wall.distance < ahead + In + 0.04f)
                {
                    return false;
                }
                goesOn = IsSteep(wall.normal) && IsClimbable(wall.collider);
            }
            Casts++;
            if (!Physics.Raycast(from + towards * (ahead + In), Vector3.down, out RaycastHit top, 0.32f, Layers.World, QueryTriggerInteraction.Ignore) || top.normal.y < 0.7f)
            {
                // the end of a post is easy to miss. Inside of something a cast finds nothing, so the middle of a post is no end
                Casts++;
                if (!Physics.SphereCast(from + towards * (ahead + In) + Vector3.up * 0.08f, 0.1f, Vector3.down, out top, 0.32f, Layers.World, QueryTriggerInteraction.Ignore) || top.normal.y < 0.3f)
                {
                    return false;
                }
            }
            edge = from + towards * ahead;
            edge.y = top.point.y;
            return true;
        }

        /// <summary>How far something steep is from here.</summary>
        public bool FindAhead(Vector3 from, Vector3 towards, float reach, out float ahead)
        {
            Casts++;
            bool isThere = Physics.Raycast(from, towards, out RaycastHit hit, reach, Layers.World, QueryTriggerInteraction.Ignore) && IsSteep(hit.normal);
            ahead = hit.distance;
            return isThere;
        }

        /// <summary>
        /// The wall below an edge in front of somebody who stands above it, for climbing down backwards. A low wall along the edge
        /// is no obstacle.
        /// </summary>
        /// <param name="towards">Flat way from the hanging body to the wall, so back to where it stands.</param>
        public bool FindWayDown(Vector3 feet, Vector3 way, out Vector3 centre, out Vector3 towards, out Vector3 edge, out Collider below)
        {
            const float Step = 0.12f, Highest = 1.25f;
            centre = towards = edge = default;
            below = null;
            float top = feet.y, there = -1f;
            for (float along = 0.18f; along < config.EdgeReach + 0.5f; along += Step)
            {
                Casts++;
                if (!Physics.Raycast(new Vector3(feet.x, feet.y + Highest, feet.z) + way * along, Vector3.down, out RaycastHit hit, Highest + config.LeastDrop, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    there = along;
                    break;
                }
                if (hit.point.y < top - 0.5f)
                {
                    // the top of a cornice just below the edge. It has to go down far enough in front of that
                    Casts++;
                    if (Physics.Raycast(new Vector3(feet.x, feet.y, feet.z) + way * (along + config.StepOut), Vector3.down, config.LeastDrop, Layers.World, QueryTriggerInteraction.Ignore))
                    {
                        return false;
                    }
                    there = along;
                    break;
                }
                if (hit.point.y > feet.y + Highest - 0.05f)
                {
                    return false;       // a wall, not an edge
                }
                top = hit.point.y;
                if (along > config.EdgeReach && top < feet.y + 0.2f)
                {
                    return false;
                }
            }
            if (there < 0f)
            {
                return false;
            }
            Vector3 beyond = feet + way * (there + 0.55f);
            beyond.y = top - 0.45f;
            Casts += 2;
            if (!Physics.SphereCast(beyond, 0.06f, -way, out RaycastHit wall, 1.2f, Layers.World, QueryTriggerInteraction.Ignore)
                || !IsSteep(wall.normal) || !IsClimbable(wall.collider))
            {
                return false;
            }
            towards = -Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
            if (Vector3.Dot(towards, -way) < 0.35f)
            {
                return false;
            }
            Vector3 over = wall.point + towards * 0.08f;
            over.y = top + 0.3f;
            if (!Physics.Raycast(over, Vector3.down, out RaycastHit lip, 0.6f, Layers.World, QueryTriggerInteraction.Ignore) || lip.normal.y < 0.7f)
            {
                return false;
            }
            edge = new Vector3(wall.point.x, lip.point.y, wall.point.z);
            centre = edge - towards * config.BodyGap + Vector3.down * config.TopRoom;
            below = wall.collider;
            for (int i = 0; i < 3; i++)
            {
                if (IsFree(centre))
                {
                    return IsFree(centre + Vector3.up * 0.6f);
                }
                centre -= towards * 0.12f;      // a cornice under it keeps the body further out
            }
            return false;
        }

        // ------------------------------------------------------------------ hands and feet
        /// <summary>
        /// Where a hand or foot finds hold: an edge near the place it reaches for, or else the wall there. Two or three casts.
        /// </summary>
        /// <param name="from">Beside the middle of the body, square to that place.</param>
        /// <param name="into">To the wall.</param>
        /// <param name="depth">Where the wall usually is from there, m.</param>
        /// <param name="low">Hands only: how far below that place an edge may be when there is no wall there, m.</param>
        public bool FindHold(Vector3 from, Vector3 into, float depth, bool isHand, float low, out WallHold hold)
        {
            hold = default;
            const float Tip = 0.04f;
            Casts++;
            bool isWall = Physics.SphereCast(from, Tip, into, out RaycastHit wall, depth + LimbIn, Layers.World, QueryTriggerInteraction.Ignore);
            float there = isWall ? Mathf.Min(wall.distance + Tip, depth + 0.1f) : depth;
            Vector3 flat = Vector3.ProjectOnPlane(into, Vector3.up).normalized;
            float above = isHand ? 0.17f : 0.10f, down = !isHand ? 0.24f : isWall && wall.distance < depth + 0.12f ? 0.30f : above + low;
            if (FindTop(from + flat * (there + 0.05f), above, down, out RaycastHit top) || FindTop(from + flat * (there - 0.045f), above, down, out top))
            {
                hold.Point = top.point;
                hold.Normal = Vector3.up;
                hold.Space = top.collider.transform;
                hold.IsEdge = true;
                hold.IsThin = isHand && IsThin(ref hold.Point, flat);
                return true;
            }
            if (!isWall)
            {
                return false;
            }
            hold.Point = wall.point;
            hold.Normal = wall.normal;
            hold.Space = wall.collider.transform;
            return true;
        }

        /// <summary>
        /// Something thin enough to put its arms round, such as a lamp post: the middle of it and how thick it is there. Two casts.
        /// </summary>
        public bool FindPole(Vector3 from, Vector3 into, float depth, float thickest, out Vector3 middle, out float radius, out Transform space)
        {
            middle = default;
            radius = 0f;
            space = null;
            Vector3 flat = Vector3.ProjectOnPlane(into, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, flat);
            Casts++;
            if (!Physics.SphereCast(from, 0.08f, flat, out RaycastHit front, depth + 0.3f, Layers.World, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            // from both sides, a little behind the front of it
            float reach = thickest + 0.15f, there = Vector3.Dot(front.point - from, flat) + 0.05f;
            Vector3 at = from + flat * there;
            Casts += 2;
            if (!Physics.Raycast(at - side * reach, side, out RaycastHit left, 2f * reach, Layers.World, QueryTriggerInteraction.Ignore)
                || !Physics.Raycast(at + side * reach, -side, out RaycastHit right, 2f * reach, Layers.World, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            float width = Vector3.Dot(right.point - left.point, side);
            if (width <= 0.02f || width > 2f * thickest || left.distance < 0.02f || right.distance < 0.02f)
            {
                return false;
            }
            // seen there it is a little narrower than in the middle
            radius = Mathf.Max(width * 0.5f, 0.03f);
            middle = (left.point + right.point) * 0.5f + flat * Mathf.Max(radius - 0.05f, 0f);
            space = front.collider.transform;
            return true;
        }

        /// <summary>Whether fingers go all the way round this edge. Then the point moves to the middle of it.</summary>
        private bool IsThin(ref Vector3 point, Vector3 into)
        {
            const float Thickest = 0.13f, Under = 0.02f, Beyond = 0.17f;        // m
            Casts++;
            if (!Physics.Raycast(point + into * Beyond + Vector3.down * Under, -into, out RaycastHit back, Beyond, Layers.World, QueryTriggerInteraction.Ignore))
            {
                return false;       // it goes on behind the edge
            }
            Casts += 2;
            if (!Physics.Raycast(point - into * Beyond + Vector3.down * Under, into, out RaycastHit front, 2f * Beyond, Layers.World, QueryTriggerInteraction.Ignore)
                || Vector3.Dot(back.point - front.point, into) > Thickest)
            {
                return false;
            }
            Vector3 middle = (back.point + front.point) * 0.5f;
            if (!Physics.Raycast(middle + Vector3.down * Beyond, Vector3.up, out RaycastHit under, Beyond, Layers.World, QueryTriggerInteraction.Ignore) || point.y - under.point.y > Thickest)
            {
                return false;
            }
            middle.y = (point.y + under.point.y) * 0.5f;
            point = middle;
            return true;
        }

        private bool FindTop(Vector3 at, float above, float down, out RaycastHit top)
        {
            Casts++;
            return Physics.Raycast(at + Vector3.up * above, Vector3.down, out top, down, Layers.World, QueryTriggerInteraction.Ignore) && top.normal.y > 0.75f;
        }

        // ------------------------------------------------------------------ taking hold
        /// <summary>
        /// The wall somebody at centre wants to take hold of. On foot it has to go up past the hands, or everything knee-high would be
        /// a wall; in the air any piece of it will do.
        /// </summary>
        public bool FindWall(Vector3 centre, Vector3 want, float reach, bool isOnFoot, out Vector3 point, out Vector3 normal, out Collider on)
        {
            if (FindWall(centre, want, want, reach, isOnFoot, out point, out normal, out on))
            {
                return true;
            }
            if (isOnFoot)
            {
                // a post or a trunk just beside the way it goes
                const float Beside = 20f;
                return FindWall(centre, want, Quaternion.Euler(0f, Beside, 0f) * want, reach, true, out point, out normal, out on)
                    || FindWall(centre, want, Quaternion.Euler(0f, -Beside, 0f) * want, reach, true, out point, out normal, out on);
            }
            const float Aside = 38f;        // degrees
            return FindWall(centre, want, Quaternion.Euler(0f, Aside, 0f) * want, reach, false, out point, out normal, out on)
                || FindWall(centre, want, Quaternion.Euler(0f, -Aside, 0f) * want, reach, false, out point, out normal, out on);
        }

        private bool FindWall(Vector3 centre, Vector3 want, Vector3 way, float reach, bool isOnFoot, out Vector3 point, out Vector3 normal, out Collider on)
        {
            point = normal = default;
            on = null;
            float least = float.PositiveInfinity, cos = Mathf.Cos((isOnFoot ? config.FacingAngle : config.AirAngle) * Mathf.Deg2Rad);
            bool isHigh = false;
            Vector3 total = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                float up = i == 0 ? 0f : i == 1 ? config.LeastHeight : 0.42f;
                if (!isOnFoot && i == 1)
                {
                    up = -0.3f;
                }
                Casts++;
                if (!Physics.SphereCast(centre + Vector3.up * up, Thick, way, out RaycastHit hit, reach, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }
                isHigh |= i == 1;
                if (!IsSteep(hit.normal) || !IsClimbable(hit.collider))
                {
                    continue;
                }
                total += Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                if (hit.distance < least)
                {
                    least = hit.distance;
                    point = hit.point;
                    on = hit.collider;
                }
            }
            if (on == null || isOnFoot && !isHigh || total.sqrMagnitude < 0.01f)
            {
                return false;
            }
            normal = total.normalized;
            if (Vector3.Dot(-normal, want) > cos)
            {
                return true;
            }
            // something round is taken from any side, as long as it stands in the way
            Vector3 to = Vector3.ProjectOnPlane(point - centre, Vector3.up).normalized;
            if (Vector3.Dot(to, want) < cos || !IsNarrow(point, to, 0.34f))
            {
                return false;
            }
            normal = -to;
            return true;
        }

        /// <summary>There is nothing this far to the left and to the right of it.</summary>
        private bool IsNarrow(Vector3 point, Vector3 way, float beside)
        {
            Vector3 side = Vector3.Cross(Vector3.up, way) * beside, from = point - way * 0.3f;
            Casts += 2;
            return !Physics.Raycast(from + side, way, 0.6f, Layers.World, QueryTriggerInteraction.Ignore)
                && !Physics.Raycast(from - side, way, 0.6f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// The front edge of something flat that both hands can take from the air: an awning, a canopy, a balcony, a roof. For
        /// where there is no wall under it.
        /// </summary>
        /// <param name="edge">On the edge, on top.</param>
        /// <param name="normal">Flat, away from it.</param>
        public bool FindLedge(Vector3 centre, Vector3 want, float reach, out Vector3 edge, out Vector3 normal, out Collider on)
        {
            const float Step = 0.13f;
            edge = normal = default;
            on = null;
            float highest = config.EdgeAbove;
            // first something flat; then once more with a thick cast, for rails that fit between two thin ones
            for (int i = 0; i < 2; i++)
            {
                for (float far = 0.2f; far < reach + 0.05f; far += Step)
                {
                    Casts++;
                    Vector3 from = centre + want * far + Vector3.up * highest;
                    RaycastHit top;
                    bool isTop = i == 0
                        ? Physics.Raycast(from, Vector3.down, out top, highest - 0.05f, Layers.World, QueryTriggerInteraction.Ignore) && top.normal.y >= 0.7f
                        : Physics.SphereCast(from, Step * 0.5f, Vector3.down, out top, highest - 0.05f, Layers.World, QueryTriggerInteraction.Ignore) && top.normal.y > 0.3f;
                    if (!isTop)
                    {
                        continue;
                    }
                    return FindFront(centre - want * 0.1f, want, top.point.y, far + 0.3f, out edge, out normal, out on)
                        && Vector3.Dot(-normal, want) > Mathf.Cos(config.AirAngle * Mathf.Deg2Rad);
                }
            }
            return false;
        }

        /// <summary>
        /// The top of a narrow front such as that of an eave, for a body that is already on it: from below the chest up to the hands.
        /// A cornice or a sill with more wall above it is none.
        /// </summary>
        public bool FindLip(Vector3 centre, Vector3 towards, out Vector3 edge)
        {
            const float Step = 0.05f, Back = 0.1f, Lowest = 0.45f;
            edge = default;
            float highest = config.TopRoom + 0.05f;
            for (float far = 0.2f; far < config.BodyGap + 0.3f; far += Step)
            {
                Casts++;
                if (!Physics.Raycast(centre + towards * far + Vector3.up * highest, Vector3.down, out RaycastHit top, highest + Lowest, Layers.World, QueryTriggerInteraction.Ignore)
                    || top.normal.y < 0.7f)
                {
                    continue;
                }
                // two heights, because the front of one row of shingles is no wall
                return FindFront(centre - towards * Back, towards, top.point.y, far + Back + 0.1f, out edge, out _, out _)
                    && !(IsWallOver(edge, towards, 0.25f) && IsWallOver(edge, towards, 0.45f));
            }
            return false;
        }

        private bool IsWallOver(Vector3 edge, Vector3 towards, float up)
        {
            const float Back = 0.2f;
            Casts++;
            return Physics.Raycast(edge - towards * Back + Vector3.up * up, towards, out RaycastHit wall, Back + config.StepIn, Layers.World, QueryTriggerInteraction.Ignore)
                && IsSteep(wall.normal);
        }

        /// <summary>Along an edge by hand: another edge of about the same height across the way, as in the corner of a yard.</summary>
        /// <param name="way">Along the edge, the way it goes.</param>
        public bool FindInnerCorner(Vector3 centre, Vector3 way, Vector3 edge, out EdgeSpot spot)
        {
            return FindSpot(centre, way, edge.y, config.BodyGap + 0.02f, out spot) && Vector3.Dot(spot.Away, way) < -0.6f;
        }

        /// <summary>
        /// Where an edge goes on when it ends here: straight on behind a gap that an arm reaches over, or round the corner. The
        /// end of a rail or a beam is no corner.
        /// </summary>
        public bool FindNext(Vector3 edge, Vector3 towards, Vector3 way, out EdgeSpot spot)
        {
            const float Step = 0.15f, Back = 0.3f, Deep = 0.14f;
            for (float far = Step; far < config.HandOver + 0.01f; far += Step)
            {
                if (FindSpot(edge + way * far - towards * Back, towards, edge.y, Back + 0.25f, out spot) && Vector3.Dot(spot.Away, -towards) > 0.7f
                    && IsClear(edge - towards * Back, spot.Edge - towards * Back))
                {
                    return true;
                }
            }
            Vector3 beyond = edge + way * (Back + 0.1f);
            return FindSpot(beyond + towards * Deep, -way, edge.y, 2f * Back + 0.1f, out spot) && Vector3.Dot(spot.Away, way) > 0.5f
                && FindSpot(beyond + towards * config.LeastSide, -way, edge.y, 2f * Back + 0.3f, out EdgeSpot further) && Vector3.Dot(further.Away, spot.Away) > 0.8f;
        }

        /// <summary>Whether the edge is still there a hand further on.</summary>
        public bool GoesOn(Vector3 edge, Vector3 towards)
        {
            const float Back = 0.2f;
            return FindSpot(edge - towards * Back, towards, edge.y, 2f * Back, out _);
        }

        private bool FindSpot(Vector3 from, Vector3 way, float height, float reach, out EdgeSpot spot)
        {
            bool isThere = FindFront(from, way, height, reach, out Vector3 edge, out Vector3 away, out Collider on);
            spot = new EdgeSpot { Edge = edge, Away = away, On = on };
            return isThere;
        }

        /// <summary>Hands pass here, above whatever is lower than the edge.</summary>
        private bool IsClear(Vector3 from, Vector3 to)
        {
            Casts++;
            return !Physics.Linecast(from + Vector3.up * 0.05f, to + Vector3.up * 0.05f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        private bool FindTopBehind(Vector3 at, out RaycastHit top)
        {
            Casts++;
            return Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out top, 0.35f, Layers.World, QueryTriggerInteraction.Ignore) && top.normal.y >= 0.7f;
        }

        /// <summary>The edge at about this height, seen from in front of it.</summary>
        public bool FindFront(Vector3 from, Vector3 towards, float height, float reach, out Vector3 edge, out Vector3 normal, out Collider on)
        {
            const float Below = 0.03f;      // the thinnest edges in town are 0.05 m
            edge = normal = default;
            on = null;
            from.y = height - Below;
            Casts++;
            if (!Physics.Raycast(from, towards, out RaycastHit front, reach, Layers.World, QueryTriggerInteraction.Ignore) || !HasEdges(front.collider))
            {
                return false;
            }
            Vector3 flat = Vector3.ProjectOnPlane(front.normal, Vector3.up);
            if (flat.magnitude < 0.5f)
            {
                return false;
            }
            // the last one is for a rail or a frame that is thinner than that
            if (!FindTopBehind(front.point + towards * 0.06f, out RaycastHit top) && !FindTopBehind(front.point + towards * Rolled, out top) && !FindTopBehind(front.point + towards * 0.015f, out top))
            {
                return false;
            }
            // it was felt a little behind the front, where a sloping roof is higher already. Too high, the next look would pass over the edge.
            // A roof so steep that it is the front itself carries him on upwards
            bool isRoofItself = Vector3.Dot(front.normal, top.normal) > 0.95f;
            float uphill = isRoofItself ? 0f : Mathf.Max(0f, -Vector3.Dot(top.normal, towards) / top.normal.y) * Vector3.Dot(top.point - front.point, towards);
            edge = new Vector3(front.point.x, top.point.y - uphill, front.point.z);
            normal = flat.normalized;
            on = front.collider;
            return true;
        }
    }
}
