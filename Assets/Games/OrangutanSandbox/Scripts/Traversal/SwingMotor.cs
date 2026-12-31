using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The body on the end of an arm: a weight that turns round a hand. It keeps the speed it is given along the arc, takes the
    /// speed along the arm out over a short stretch, and stays out of walls, floors and slabs. The hold may stand still, move or
    /// turn. All velocities are in the world, m/s.
    /// </summary>
    public sealed class SwingMotor
    {
        public const float BodyRadius = 0.2f;          // m; what may not go into a wall. The rest of the body bends round it
        private const float Skin = 0.02f;               // m; it stops this far in front of a surface
        private const float NearHand = 0.55f;           // m; what is this close to the hand is the hold itself
        private const float ShortestArm = 0.5f;         // m; the most an arm bends when the body flies in towards the hand
        private const float SlackSpeed = 2.5f;          // m/s; how fast a bent arm lets the body out again
        private const float SlackPull = 80f;            // m/s2
        private const float PinnedSeconds = 0.12f;
        private const int Slides = 3;                   // surfaces it can touch in one step
        private const int Tilts = 7, Ways = 8;

        private static readonly RaycastHit[] hits = new RaycastHit[16];

        private Vector3 wayOut, open;
        private bool isGettingOut, isPinned;
        private float pinnedFor;

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        /// <summary>It started inside a surface, for example on a hold above a slab, and is on its way out.</summary>
        public bool IsGettingOut => isGettingOut;

        /// <param name="openSide">Flat, where there is room beside the hold, for when it hangs inside something. Zero: anywhere.</param>
        public void Take(Vector3 position, Vector3 velocity, Vector3 openSide)
        {
            open = openSide;
            Position = position;
            Velocity = velocity;
            isGettingOut = isPinned = false;
            pinnedFor = 0f;
        }

        /// <summary>One physics step. The push is an acceleration from the stick or the blower, m/s2; drag is the share of the speed lost per second, most the top speed, m/s.</summary>
        public void Step(Vector3 pivot, Vector3 carry, Vector3 push, Vector3 thrust, float drag, float most, OrangutanTuning tuning, float dt)
        {
            Vector3 arm = Position - pivot;
            float length = Mathf.Max(arm.magnitude, 0.01f);
            Vector3 rope = arm / length;
            if (FindWayOut(pivot, rope, tuning.ArmLength))
            {
                Vector3 next = pivot + Vector3.RotateTowards(rope, wayOut, tuning.WayOutSpeed * dt / length, 0f) * Mathf.MoveTowards(length, tuning.ArmLength, tuning.WayOutSpeed * dt);
                Velocity = (next - Position) / dt + carry;
                Position = next + carry * dt;
                return;
            }

            Vector3 velocity = Velocity - carry + Vector3.down * (tuning.Gravity * dt) + thrust * dt;
            // pumping only helps along the arc, and fades near the top so it never becomes a motor
            velocity += Vector3.ProjectOnPlane(push, rope) * (Mathf.Clamp01(-rope.y + 0.25f) * dt);
            Vector3 around = Vector3.ProjectOnPlane(velocity, rope) * (1f - drag * dt);
            float speed = around.magnitude;
            if (speed > most)
            {
                // a grab may bring more than anybody can pump up to. The arm brakes that part, but not all at once
                around *= Mathf.Max(most, speed - tuning.GrabBrake * dt) / speed;
                speed = around.magnitude;
            }
            // the weight along the arm is what the hand carries, so only speed that was there before can stretch it
            float outwards = AlongArm(Vector3.Dot(Velocity - carry, rope), length, tuning, dt);

            float longer = Mathf.Clamp(length + outwards * dt, ShortestArm, Mathf.Max(length, tuning.ArmLength + tuning.MaxStretch));
            outwards = (longer - length) / dt;
            Vector3 turned = rope;
            if (speed > 1e-3f)
            {
                Quaternion turn = Quaternion.AngleAxis(speed * dt / length * Mathf.Rad2Deg, Vector3.Cross(rope, around));
                turned = turn * rope;
                around = turn * around;
            }
            Vector3 goal = pivot + turned * longer;
            velocity = around + turned * outwards;
            Vector3 place = Sweep(pivot, goal, ref velocity, tuning);
            Position = place + carry * dt;
            Velocity = velocity + carry;
            // on top of the thing it hangs from, with nowhere to fall: it lets itself down again
            pinnedFor = place != goal && turned.y > -0.3f && velocity.sqrMagnitude < 1f ? pinnedFor + dt : 0f;
            isPinned = pinnedFor > PinnedSeconds && FindRoom(pivot, Vector3.down, tuning.ArmLength, open, out wayOut);
            isGettingOut = isPinned;
        }

        /// <summary>Speed along the arm after one step; positive is away from the hand.</summary>
        private static float AlongArm(float outwards, float length, OrangutanTuning tuning, float dt)
        {
            float over = length - tuning.ArmLength;
            // longer than an arm gets by itself: something was in the way at the grab, and now it pulls itself up
            float recovery = over > tuning.MaxStretch ? SlackSpeed : tuning.StretchRecovery;
            if (over < 0f && outwards < SlackSpeed)
            {
                // the arm is bent: nothing holds the body, and it opens again by itself
                return Mathf.Min(Mathf.MoveTowards(outwards, SlackSpeed, SlackPull * dt), -over / dt);
            }
            if (outwards > 0f)
            {
                float taken = Mathf.Min(outwards * dt / Mathf.Max(tuning.StretchPerSpeed, dt), tuning.FlightPull * dt);
                outwards -= taken;
                return over < 0f ? Mathf.Max(outwards, Mathf.Min(SlackSpeed, -over / dt)) : outwards < 0.2f ? Mathf.Max(-over / dt, -recovery) : outwards;
            }
            return Mathf.Max(-over / dt, Mathf.MoveTowards(outwards, -recovery, tuning.FlightPull * dt));
        }

        // ------------------------------------------------------------------ walls
        /// <summary>
        /// Moves the body as far as it can go. Only speed into a surface is lost, with a small bounce; what is left slides on
        /// along the surface, still on the arc.
        /// </summary>
        private Vector3 Sweep(Vector3 pivot, Vector3 goal, ref Vector3 velocity, OrangutanTuning tuning)
        {
            Vector3 from = Position;
            for (int i = 0; i < Slides; i++)
            {
                Vector3 step = goal - from;
                float distance = step.magnitude;
                if (distance < 1e-5f || !Hits(pivot, from, step / distance, distance + Skin, out RaycastHit hit))
                {
                    return goal;
                }
                from += step / distance * Mathf.Clamp(hit.distance - Skin, 0f, distance);
                Vector3 rope = (from - pivot).normalized;
                // the bounce stays square to the arm: anything else would be turned back into the wall by the next step
                Vector3 away = Vector3.ProjectOnPlane(hit.normal, rope);
                if (away.sqrMagnitude < 0.04f)
                {
                    velocity *= -tuning.WallBounce;
                    return from;
                }
                away.Normalize();
                float into = Vector3.Dot(velocity, away);
                if (into < 0f)
                {
                    velocity -= away * (into * (into < -1f ? 1f + tuning.WallBounce : 1f));
                }
                Vector3 rest = Vector3.ProjectOnPlane(goal - from, away);
                goal = pivot + (from + rest - pivot).normalized * (from - pivot).magnitude;
            }
            return from;
        }

        private static bool Hits(Vector3 pivot, Vector3 from, Vector3 way, float distance, out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.SphereCastNonAlloc(from, BodyRadius, way, hits, distance, Layers.World, QueryTriggerInteraction.Ignore);
            float least = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                // a distance of 0 is something it was in already, and what it only passes along is not in the way
                if (hits[i].distance <= 0f || hits[i].distance >= least || Vector3.Dot(way, hits[i].normal) > -0.02f || (hits[i].point - pivot).sqrMagnitude < NearHand * NearHand)
                {
                    continue;
                }
                least = hits[i].distance;
                nearest = hits[i];
            }
            return least < float.MaxValue;
        }

        private bool FindWayOut(Vector3 pivot, Vector3 rope, float length)
        {
            if (IsRoomAt(Position, BodyRadius - Skin) && !(isPinned && Vector3.Angle(rope, wayOut) > 5f))
            {
                isGettingOut = isPinned = false;
                return false;
            }
            if (!isGettingOut)
            {
                isGettingOut = FindRoom(pivot, rope, length, open, out wayOut);
            }
            return isGettingOut;
        }

        /// <summary>
        /// The side of a hold on which there is the most air below: off a balcony, away from a wall. Flat, length 1.
        /// False: it is much the same all round, as at a branch.
        /// </summary>
        public static bool FindOpenSide(Vector3 hand, out Vector3 side)
        {
            const float Beside = 0.6f, Deepest = 3f, Clear = 0.15f;     // m
            side = Vector3.zero;
            for (int i = 0; i < Ways; i++)
            {
                Vector3 way = Quaternion.AngleAxis(i * 360f / Ways, Vector3.up) * Vector3.forward, from = hand + Vector3.up * 0.12f;
                if (Physics.Raycast(from, way, Beside, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }
                bool isFloor = Physics.Raycast(from + way * Beside, Vector3.down, out RaycastHit floor, Deepest, Layers.World, QueryTriggerInteraction.Ignore);
                side += way * ((isFloor ? floor.distance : Deepest) / Ways);
            }
            if (side.magnitude < Clear)
            {
                side = Vector3.zero;
                return false;
            }
            side.Normalize();
            return true;
        }

        private static bool IsRoomAt(Vector3 point, float radius) => !Physics.CheckSphere(point, radius, Layers.World, QueryTriggerInteraction.Ignore);

        /// <summary>
        /// The direction from the hand closest to this one in which the body hangs free, on the open side when that is known.
        /// False: there is none.
        /// </summary>
        public static bool FindRoom(Vector3 pivot, Vector3 rope, float length, Vector3 openSide, out Vector3 free)
        {
            free = rope;
            if (IsRoomAt(pivot + rope * length, BodyRadius + Skin))
            {
                return true;
            }
            Vector3 side = Vector3.Cross(rope, Mathf.Abs(rope.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            float least = float.MaxValue;
            Vector3 best = rope;
            for (int tilt = 1; tilt <= Tilts; tilt++)
            {
                for (int way = 0; way < Ways; way++)
                {
                    free = Quaternion.AngleAxis(way * 360f / Ways, rope) * (Quaternion.AngleAxis(tilt * 90f / Tilts, side) * rope);
                    float cost = tilt / (float)Tilts - 0.5f * Vector3.Dot(free, openSide);      // the least tilt, but on the open side
                    if (free.y < 0.1f && cost < least && IsRoomAt(pivot + free * length, BodyRadius + Skin))
                    {
                        least = cost;
                        best = free;
                    }
                }
            }
            free = best;
            return least < float.MaxValue;
        }
    }
}
