using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The rules for choosing a hold, as pure functions of a snapshot and a query. Every IGripQuery uses these, so they all
    /// agree. No physics, no scene, no garbage.
    /// </summary>
    public static class GripRules
    {
        /// <summary>Holds this far beyond the reach are still listed, as out of reach. Further ones are not mentioned at all.</summary>
        public const float ListedBeyondReach = 1.5f;

        private const float LeastAhead = 0.15f;         // cosine; more than about 80 degrees off is the wrong way
        private const float OverheadDistance = 0.8f;    // flat distance under which there is no direction to speak of
        private const float OverheadScore = 0.6f;
        private const float SpotsApart = 0.2f;
        private const float SideSlack = 0.15f;          // somebody straight below an edge may be a little behind it

        /// <summary>Adds the spots on this hold, usable or not, when it is anywhere near. The list stays in order, whatever order the holds come in.</summary>
        public static void Evaluate(in GripSnapshot grip, in GripQuery query, List<GripCandidate> candidates)
        {
            if (grip.Id == query.Holding)
            {
                return;
            }
            float listed = query.Reach + ListedBeyondReach;
            Vector3 nearest = grip.Closest(query.ShoulderNow);
            if ((nearest - query.ShoulderNow).sqrMagnitude > listed * listed)
            {
                return;
            }
            GripCandidate ahead = Judge(grip, query, grip.IsSpan ? grip.Closest(query.ShoulderSoon) : nearest);
            Insert(ahead, candidates);
            if (!grip.IsSpan || (nearest - ahead.Point).sqrMagnitude < SpotsApart * SpotsApart)
            {
                return;
            }
            GripCandidate near = Judge(grip, query, nearest);
            near.Spot = 1;
            if (near.Rejection == GripRejection.None && ahead.Rejection == GripRejection.None)
            {
                near.Score = Mathf.Max(near.Score, ahead.Score);    // only for when the spot ahead turns out to be blocked
            }
            Insert(near, candidates);
        }

        // List.Sort makes garbage; the lists are short
        private static void Insert(in GripCandidate candidate, List<GripCandidate> candidates)
        {
            int low = 0, high = candidates.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (candidates[middle].CompareTo(candidate) < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }
            candidates.Insert(low, candidate);
        }

        private static GripCandidate Judge(in GripSnapshot grip, in GripQuery query, Vector3 point)
        {
            Vector3 to = point - query.ShoulderNow;
            float distance = to.magnitude;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float side = flat.magnitude < OverheadDistance ? OverheadScore : Vector3.Dot(flat.normalized, query.Direction);
            GripCandidate candidate = new GripCandidate
            {
                Id = grip.Id,
                Tick = query.Tick,
                Point = point,
                LocalPoint = grip.ToLocal(point),
                Rejection = Reject(grip, query, to, distance, side),
            };
            if (candidate.Rejection == GripRejection.None)
            {
                candidate.Score = Score(grip, query, point, to, distance, side);
            }
            return candidate;
        }

        private static GripRejection Reject(in GripSnapshot grip, in GripQuery query, Vector3 to, float distance, float side)
        {
            if (!grip.IsEnabled)
            {
                return GripRejection.Disabled;
            }
            if (grip.Id == query.OutgoingGuard)
            {
                return GripRejection.JustReleased;
            }
            if ((grip.Actions & query.NeededActions) != query.NeededActions)
            {
                return GripRejection.WrongAction;
            }
            if ((grip.Hands & query.FreeHands) == HandMask.None)
            {
                return GripRejection.NoFreeHand;
            }
            if (query.IsFromCart && grip.Kind is GripKind.LampPost or GripKind.Rope)
            {
                return GripRejection.NotFromTheCart;
            }
            if (distance > query.Reach)
            {
                return GripRejection.OutOfReach;
            }
            if (to.y > query.MaxRise)
            {
                return GripRejection.TooHigh;
            }
            if (to.y < -query.MaxDrop)
            {
                return GripRejection.TooLow;
            }
            if (side < LeastAhead)
            {
                return GripRejection.WrongDirection;
            }
            if (grip.ApproachNormal != Vector3.zero && Vector3.Dot(-to, grip.ApproachNormal) < distance * grip.ApproachCos - SideSlack)
            {
                return GripRejection.WrongSide;
            }
            return GripRejection.None;
        }

        private static float Score(in GripSnapshot grip, in GripQuery query, Vector3 point, Vector3 to, float distance, float side)
        {
            float hurry = Mathf.Clamp01(query.Velocity.magnitude / query.Rules.PerpendicularFullSpeed);
            float score = Mathf.Abs(distance - query.IdealReach) * 0.55f - side * 7f - Mathf.Clamp(to.y, -3f, 4f) * 0.45f;
            score += grip.Kind == GripKind.Ledge ? 4f : 0f;
            score -= SpeedKept(query, point) * query.Rules.PerpendicularWeight * hurry;
            score += (1f - RoomToGoOn(grip, query)) * query.Rules.OnwardWeight;
            if (grip.Id == query.CurrentTarget)
            {
                score -= query.Rules.KeepTarget;
            }
            return score;
        }

        /// <summary>1 when the body can swing on past the hold in the wanted direction, 0 when that ends against the wall it is on.</summary>
        private static float RoomToGoOn(in GripSnapshot grip, in GripQuery query)
        {
            if (grip.SurfaceNormal == Vector3.zero)
            {
                return 1f;
            }
            float into = Mathf.Clamp01(-Vector3.Dot(query.Direction, grip.SurfaceNormal));
            float room = grip.ClearanceMetres <= 0f ? 1f : Mathf.Clamp01(grip.ClearanceMetres / query.Rules.ArmLength);
            return (1f - into) * room;
        }

        /// <summary>
        /// The share of its speed the orangutan would keep if it went for this spot now: 1 when the arm would be square to
        /// the direction of travel. That is the direction it arrives in, which the current velocity sets through the timing
        /// of the release; the direction it moves in right now is gone by the time the hand closes.
        /// </summary>
        private static float SpeedKept(in GripQuery query, Vector3 point)
        {
            Vector3 hang = point + Vector3.down * query.Rules.HangDrop;
            Vector3 to = hang - query.BodyCentre;
            float timing = query.Holding.IsNone ? query.Rules.LeapTiming
                : Timing(query.Velocity, query.HoldingPoint, point, query.Rules);
            float time = FlightTime(to.magnitude, timing, query.Rules, out float gravity);
            Vector3 travel = ArcVelocity(to, time, 0f, gravity).normalized;
            Vector3 arm = (hang - travel * query.Rules.CatchDistance - point).normalized;
            return Vector3.ProjectOnPlane(travel, arm).magnitude;
        }

        /// <summary>How well a release is timed: 1 at full speed towards the next hold, 0 when hanging still, -1 when swinging away from it.</summary>
        public static float Timing(Vector3 velocity, Vector3 from, Vector3 to, in GripScoreRules rules)
        {
            float towards = Vector3.Dot(velocity, (to - from).normalized);
            return Mathf.Clamp(towards / (towards < 0f ? rules.BackswingSpeed : rules.TimedReleaseSpeed), -1f, 1f);
        }

        /// <summary>
        /// Seconds that a flight over this distance takes. A slow one is a high lob. A fast one would be flat and catch on the
        /// edges of the roofs, so it keeps the height it has at ArcSpeedTimed and falls faster instead.
        /// </summary>
        public static float FlightTime(float distance, float timing, in GripScoreRules rules, out float gravity)
        {
            float time = FlightTime(distance, timing, timing < 0f ? rules.ReachSpeedBackswing : rules.ReachSpeedTimed, rules);
            float longer = FlightTime(distance, timing, rules.ArcSpeedTimed, rules) / time;
            gravity = rules.Gravity * Mathf.Max(1f, longer * longer);
            return time;
        }

        private static float FlightTime(float distance, float timing, float speed, in GripScoreRules rules)
        {
            return Mathf.Clamp(distance / Mathf.Lerp(rules.ReachSpeed, speed, Mathf.Abs(timing)), 0.28f, rules.LongestFlight);
        }

        /// <summary>Velocity on the arc that covers "to" in "time" seconds, with "left" seconds still to fly.</summary>
        public static Vector3 ArcVelocity(Vector3 to, float time, float left, float gravity)
        {
            return to / time + Vector3.up * (gravity * (left - 0.5f * time));
        }
    }
}
