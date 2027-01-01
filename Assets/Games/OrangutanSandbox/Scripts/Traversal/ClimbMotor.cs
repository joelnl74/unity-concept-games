using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Moves the body over whatever WallProbe feels: up, down, sideways, round corners, past sills and cornices, along an edge. It
    /// remembers its place in the space of the thing it is on, so something that moves takes it along. When it cannot go on it
    /// stays where it is. It decides nothing about letting go; OrangutanController asks it where to be and moves the body there.
    /// </summary>
    public sealed class ClimbMotor
    {
        private const float Watch = 0.22f;          // s, over which it has to get somewhere, or it is stopped
        private const float HandWidth = 0.1f;       // m
        private const float SharpestBend = 30f;     // degrees from one step along an edge to the next
        private const float FurtherBack = 0.3f;     // m, how much further than usual the wall may be when it takes hold
        private const float LookRound = 0.1f;       // s, between looks round something that hangs over it

        private readonly ClimbConfig config;
        private readonly WallProbe probe;
        private readonly BodySize body;
        private Transform support;
        private Collider on;
        private Vector3 localCentre, localTowards, localNormal;
        private Vector3 towards, normal, watched, feltOffset, feltTowards;
        private Collider followed;
        private ContactSupport mover;       // that belongs to it
        private Vector2 speed, stoppedBy, watchedStick;
        private float age, watchAge, pushedFor, lookedRound, settling;
        private bool isStopped, canGoRound, isBlockedAbove;
        private readonly EdgeTurn turn = new EdgeTurn();        // round a corner, or over to the next piece of the edge
        private bool isTurning;
        private float aside, lookedAside, asideFrom;        // on its way past something above it, m to go; and where it did that last

        public ClimbMotor(ClimbConfig config, BodySize body)
        {
            this.config = config;
            this.body = body;
            probe = new WallProbe(config);
        }

        public WallProbe Probe => probe;
        public bool IsOn { get; private set; }
        /// <summary>What it is on. Can be destroyed at any moment.</summary>
        public Transform Support => support;
        /// <summary>Middle of the body.</summary>
        public Vector3 Centre { get; private set; }
        /// <summary>Away from the wall, smoothed. Tilts down under a sill and up over an edge.</summary>
        public Vector3 Normal => normal;
        /// <summary>Flat, to the wall.</summary>
        public Vector3 Towards => towards;
        /// <summary>To the right of somebody who faces the wall, flat.</summary>
        public Vector3 Along => Vector3.Cross(Vector3.up, towards);
        /// <summary>Up over the wall.</summary>
        public Vector3 Up => Vector3.Cross(normal, -Along).normalized;
        /// <summary>How fast the wall moves, m/s.</summary>
        public Vector3 Carry { get; private set; }
        /// <summary>The hands are on an edge: a sill, a cornice, the top.</summary>
        public bool IsAtEdge { get; private set; }
        /// <summary>And there is no wall to go on above it.</summary>
        public bool IsAtTop { get; private set; }
        public Vector3 Edge { get; private set; }
        /// <summary>The player pushes one way and it cannot go there.</summary>
        public bool IsHeldBack => pushedFor > config.HeldBackAfter;
        public bool IsSettling => age < config.SettleSeconds;
        /// <summary>How far the wall may be once it has settled, m.</summary>
        private float LeastReach => config.BodyGap + Mathf.Max(config.StepIn, config.StepOut) + 0.05f;

        /// <summary>Only its hands have hold, of an edge without a wall under it.</summary>
        public bool IsHanging { get; private set; }
        /// <summary>On its way round a corner of the edge, or over a gap in it.</summary>
        public bool IsTurning => IsHanging && isTurning;

        /// <summary>Of the wall where it is, m/s. Steadier than Carry, which is only right for the step it was measured in.</summary>
        public Vector3 SupportVelocity { get; private set; }

        /// <summary>What it holds on to is still there and still solid.</summary>
        public bool IsAlive => support != null && on != null && on.enabled && on.gameObject.activeInHierarchy && (IsHanging || probe.IsClimbable(on));

        /// <summary>Takes hold with the body at centre.</summary>
        /// <param name="wallNormal">Flat.</param>
        /// <param name="point">Where it was found. It looks there first, because a post is only a hand wide.</param>
        /// <param name="velocity">As seen from the wall, m/s.</param>
        public void Take(Collider wall, Vector3 centre, Vector3 wallNormal, Vector3 point, Vector3 velocity, float reach)
        {
            IsOn = true;
            on = wall;
            support = wall.transform;
            Centre = centre;
            normal = wallNormal;
            Vector3 to = Vector3.ProjectOnPlane(point - centre, Vector3.up);
            towards = Vector3.Dot(to.normalized, -wallNormal) > 0.3f ? to.normalized : -wallNormal;
            speed = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(velocity, Along), velocity.y), config.KeepSpeed);
            age = pushedFor = watchAge = 0f;
            settling = Mathf.Max(reach, LeastReach);
            // what was found may be a ledge at the height of the hands, with the wall for the body further back
            WallFeel feel = probe.Feel(centre, towards, LeastReach + FurtherBack);
            if (feel.Holds)
            {
                settling = Mathf.Max(settling, feel.Distance + 0.05f);
            }
            lookedRound = -1f;
            feltOffset = Vector3.zero;
            feltTowards = towards;
            IsHanging = false;
            isStopped = IsAtEdge = IsAtTop = canGoRound = isTurning = false;
            aside = 0f;
            lookedAside = asideFrom = -100f;
            Carry = SupportVelocity = VelocityOf(wall, centre);
            followed = null;
            watched = centre;
            Remember();
        }

        /// <summary>Takes an edge that has no wall under it.</summary>
        public void TakeEdge(Collider thing, Vector3 centre, Vector3 edge, Vector3 edgeNormal, Vector3 velocity)
        {
            Take(thing, centre, edgeNormal, centre - edgeNormal, velocity, 1f);
            speed.y = 0f;
            IsHanging = IsAtEdge = IsAtTop = true;
            Edge = edge;
        }

        public void Leave()
        {
            IsHanging = isTurning = false;
            IsOn = IsAtEdge = IsAtTop = false;
            Carry = SupportVelocity = Vector3.zero;
            support = null;
            followed = null;
            mover = null;
            on = null;
            speed = Vector2.zero;
            pushedFor = 0f;
        }

        /// <summary>A push up that dies out by itself.</summary>
        public void Heave()
        {
            if (IsHanging)
            {
                return;
            }
            speed.y = Mathf.Max(speed.y, config.HeaveSpeed);
            isStopped = false;
        }

        /// <summary>Goes along with what it is on. First thing in every step.</summary>
        public void Follow(float dt)
        {
            Vector3 now = ContactSupport.ToWorld(support, localCentre);
            Edge += now - Centre;
            if (on != followed)
            {
                followed = on;
                mover = on.GetComponentInParent<ContactSupport>();
            }
            Carry = (now - Centre) / dt;
            if (Carry.sqrMagnitude < 1e-4f)
            {
                Carry = Vector3.zero;       // rounding
            }
            SupportVelocity = mover != null && mover.CanMove ? mover.VelocityAt(now) : Carry;
            watched += now - Centre;
            Centre = now;
            towards = support.rotation * localTowards;
            normal = support.rotation * localNormal;
            towards = Vector3.ProjectOnPlane(towards, Vector3.up).normalized;
        }

        /// <summary>Of a point on something, m/s.</summary>
        public static Vector3 VelocityOf(Collider wall, Vector3 point)
        {
            ContactSupport mover = wall.GetComponentInParent<ContactSupport>();
            if (mover != null && mover.CanMove)
            {
                return mover.VelocityAt(point);
            }
            Rigidbody body = wall.attachedRigidbody;
            return body != null ? body.GetPointVelocity(point) : Vector3.zero;
        }

        private void Remember()
        {
            Quaternion back = Quaternion.Inverse(support.rotation);
            localCentre = ContactSupport.ToLocal(support, Centre);
            localTowards = back * towards;
            localNormal = back * normal;
        }

        /// <summary>One physics step after Follow. stick is right and up, share a factor on the speed, lowest the least height of the body.</summary>
        /// <returns>False when there is no wall within reach any more.</returns>
        public bool Step(Vector2 stick, float share, float dt, float lowest)
        {
            if (age > 0f)
            {
                // the first step looks as far as the wall was offered. From then on the body is closer
                settling = Mathf.Max(LeastReach, settling - config.SettleSpeed * dt);
            }
            age += dt;
            stick = StepAside(stick, dt);
            Vector2 want = new Vector2(stick.x * config.SideSpeed, stick.y * (stick.y > 0f ? config.UpSpeed : config.DownSpeed)) * share;
            speed = Vector2.MoveTowards(speed, want, config.Pull * dt);
            if (isStopped)
            {
                // pushing on against something it cannot pass changes nothing, so it does not try again and again
                bool isElsewhere = stick.magnitude < config.StickThreshold || Vector2.Angle(stick, stoppedBy) > 35f;
                isStopped = !isElsewhere;
                speed = isStopped ? Vector2.zero : speed;
            }
            Vector3 before = Centre;
            isBlockedAbove = false;
            if (IsHanging)
            {
                bool hangs = Hang(dt) || speed.x != 0f && StopAndHang(dt);
                Notice(stick.y > 0f ? new Vector2(stick.x, 0f) : stick, (Centre - before).magnitude, share, dt);
                Remember();
                return hangs;
            }
            bool holds = Move(speed * dt, dt, lowest);
            if (!holds && speed != Vector2.zero)
            {
                // round a corner of the room one way may be open while both together are not
                bool isUpFirst = Mathf.Abs(speed.y) >= Mathf.Abs(speed.x);
                Vector2 up = new Vector2(0f, speed.y), side = new Vector2(speed.x, 0f);
                holds = speed.x != 0f && speed.y != 0f && (Move((isUpFirst ? up : side) * dt, dt, lowest) || Move((isUpFirst ? side : up) * dt, dt, lowest));
                holds = holds || speed.y > 0f && HangFromLip(dt);
                if (!holds)
                {
                    isBlockedAbove |= speed.y > 0f;
                    speed = Vector2.zero;
                    holds = Move(Vector2.zero, dt, lowest);
                }
            }
            if (!holds)
            {
                // back to where it last had the wall under its hands, a few centimetres from here
                Centre += feltOffset;
                towards = feltTowards;
                feltOffset = Vector3.zero;
                holds = Move(Vector2.zero, dt, lowest);
            }
            if (!holds && IsAtEdge)
            {
                // the wall ends below the edge it holds on to
                IsHanging = true;
                holds = Hang(dt);
                IsHanging = holds;
            }
            Notice(stick, (Centre - before).magnitude, share, dt);
            if (holds)
            {
                Remember();
            }
            return holds;
        }

        /// <summary>
        /// On the front of an eave the wall ends between the chest and the hands, lower than Move looks for an edge. It holds on to that
        /// if it can pull itself up there: under an awning the moulding of a shop front looks the same.
        /// </summary>
        private bool HangFromLip(float dt)
        {
            if (!probe.FindLip(Centre, towards, out Vector3 edge) || !OrangutanController.FindRoomAbove(edge, towards, body, out _))
            {
                return false;
            }
            Vector3 before = Edge;
            Edge = edge;
            if (!Hang(dt))
            {
                Edge = before;
                return false;
            }
            IsHanging = true;       // the front is right before its feet, but there is nothing to climb on it
            return true;
        }

        /// <summary>One step along an edge by its hands. Where there is a wall for its feet it climbs again.</summary>
        private bool Hang(float dt)
        {
            if (isTurning)
            {
                return Turn(dt);
            }
            const float Back = 0.15f;       // m, it looks from this far behind the middle of the body
            Vector3 beside = Centre + Along * (speed.x * dt);
            float side = Mathf.Abs(speed.x) > 0.05f ? Mathf.Sign(speed.x) : 0f;
            if (side != 0f && !IsSettling && probe.FindInnerCorner(Centre, Along * side, Edge, out EdgeSpot spot))
            {
                return BeginTurn(spot, side, dt);
            }
            // once it hangs, an edge further back is another edge; and it stops before the hand is at the very end, round or square
            float reach = Back + config.BodyGap + (age < 0.6f ? 0.8f : 0.3f);
            if (!probe.FindFront(beside - towards * Back, towards, Edge.y, reach, out Vector3 edge, out Vector3 away, out Collider thing)
                || side != 0f && age > 0.6f && (Vector3.Angle(away, -towards) > SharpestBend || !probe.GoesOn(edge + Along * (side * HandWidth), towards)))
            {
                return side != 0f && probe.FindNext(Edge, towards, Along * side, out spot) && BeginTurn(spot, side, dt);
            }
            Vector3 place = edge + away * config.BodyGap;
            place.y = edge.y - config.TopRoom;
            float most = (IsSettling || age < 0.4f ? config.SettleSpeed : config.StepSpeed) * dt;
            Vector3 centre = beside + Vector3.ClampMagnitude(place - beside, most);
            if (!probe.IsOpen(Centre, centre) || !probe.IsFree(centre) && probe.IsFree(Centre))
            {
                return false;
            }
            Centre = centre;
            on = thing;
            support = thing.transform;
            Edge = edge;
            IsAtEdge = IsAtTop = true;
            normal = Vector3.RotateTowards(normal, away, config.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            towards = Vector3.RotateTowards(towards, -away, config.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            if (age > 0.4f)
            {
                WallFeel feel = probe.Feel(centre, towards, config.BodyGap + 0.15f);
                IsHanging = !feel.Holds || feel.Ahead > config.BodyGap + 0.15f;
            }
            return true;
        }

        private bool BeginTurn(in EdgeSpot to, float side, float dt)
        {
            Vector3 centre = to.Edge + to.Away * config.BodyGap;
            centre.y = to.Edge.y - config.TopRoom;
            if (!probe.IsFree(centre) || !turn.Begin(support, Edge, towards, to, side, config, probe))
            {
                return false;
            }
            isTurning = true;
            return Turn(dt);
        }

        /// <summary>One step round the corner. Pushing the other way takes it back.</summary>
        private bool Turn(float dt)
        {
            turn.Advance(speed.x * dt);
            turn.Now(support, out Vector3 edge, out Vector3 facing);
            Vector3 place = edge - facing * config.BodyGap;
            place.y = edge.y - config.TopRoom;
            Centre += Vector3.ClampMagnitude(place - Centre, config.StepSpeed * dt);
            Edge = edge;
            towards = facing;
            normal = Vector3.RotateTowards(normal, -facing, config.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            IsAtEdge = IsAtTop = true;
            if (turn.IsOver)
            {
                isTurning = false;
                if (turn.IsThere && turn.To != null)
                {
                    on = turn.To;
                    support = on.transform;
                }
            }
            return true;
        }

        private bool StopAndHang(float dt)
        {
            speed.x = 0f;
            return Hang(dt);
        }

        /// <summary>Tries one move over the wall. Changes nothing when it does not end on a wall.</summary>
        private bool Move(Vector2 move, float dt, float lowest)
        {
            Vector3 centre = Centre + Along * move.x + Up * move.y;
            WallFeel feel = probe.Feel(centre, towards, settling);
            if (!feel.Holds)
            {
                return false;
            }
            bool isUnder = move.y > 0f && (feel.IsUnder || feel.Ceiling < config.BodyGap + 0.25f) && feel.Distance < config.BodyGap + config.StepOut;
            if (move.y > 0f && feel.Ceiling < config.BodyGap * 1.4f)
            {
                if (!CanGoRound(feel.Ceiling))
                {
                    isBlockedAbove = true;
                    return false;
                }
                // out along the underside of the cornice instead of up
                float share = Mathf.InverseLerp(config.BodyGap * 1.4f, config.BodyGap * 1.05f, feel.Ceiling);
                centre += (-towards - Up) * (move.y * share);
                feel = probe.Feel(centre, towards, settling + config.StepOut);
                if (!feel.Holds)
                {
                    return false;
                }
            }
            Vector3 felt = centre;
            bool isEdge = probe.FindEdge(centre, towards, feel.Ahead, out Vector3 edge, out bool goesOn);
            if (!isEdge && probe.FindAhead(centre + Vector3.up * (config.TopRoom - 0.06f), towards, feel.Ahead + config.StepOut, out float handsAhead) && handsAhead > feel.Ahead + 0.08f)
            {
                // above a cornice the wall is further back than where the body is
                isEdge = probe.FindEdge(centre, towards, handsAhead, out edge, out goesOn);
            }
            if (isEdge && !goesOn)
            {
                // nothing to climb above the edge: it hangs from it
                centre.y = Mathf.Min(centre.y, Mathf.Max(edge.y - config.TopRoom, Centre.y - config.DownSpeed * dt));
            }
            centre.y = Mathf.Max(centre.y, Mathf.Min(lowest, Centre.y));
            // back to the usual distance: away at once, closer in its own time
            float tooClose = config.BodyGap - feel.Nearest, tooFar = feel.Distance - config.BodyGap;
            if (tooClose > 0f)
            {
                centre += feel.Away * Mathf.Min(tooClose, config.LargestSpeed * dt);
            }
            else if (tooFar > 0f && !isUnder)
            {
                centre -= feel.FromPoint * Mathf.Min(tooFar, (age < 0.4f ? config.SettleSpeed : config.StepSpeed) * dt);
            }
            centre = Centre + Vector3.ClampMagnitude(centre - Centre, config.LargestSpeed * dt);
            if ((centre - Centre).sqrMagnitude > 1e-10f && (!probe.IsOpen(Centre, centre) || !probe.IsFree(centre) && probe.IsFree(Centre)))
            {
                return false;
            }
            feltOffset = felt - centre;
            feltTowards = towards;
            Centre = centre;
            on = feel.Collider;
            support = on.transform;
            IsAtEdge = isEdge;
            IsAtTop = isEdge && !goesOn;
            Edge = edge;
            normal = Vector3.RotateTowards(normal, feel.Normal, config.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            Vector3 flat = Vector3.ProjectOnPlane(-feel.Normal, Vector3.up);
            if (flat.magnitude > 0.35f)
            {
                towards = Vector3.RotateTowards(towards, flat.normalized, config.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            }
            return true;
        }

        /// <summary>Straight up under a cable or a bracket: it moves over by itself, as anybody would.</summary>
        private Vector2 StepAside(Vector2 stick, float dt)
        {
            if (stick.y < config.StickThreshold || Mathf.Abs(stick.x) > config.StickThreshold || IsAtTop)
            {
                aside = 0f;
                asideFrom = -100f;
                return stick;
            }
            bool isStill = speed.y < 0.05f && (isBlockedAbove || isStopped);
            if (aside == 0f && isStill && !IsSettling && age - lookedAside > 0.25f && Mathf.Abs(Centre.y - asideFrom) > 0.15f)
            {
                lookedAside = age;
                aside = probe.FindWayAside(Centre, Along, config.StepAside);
                asideFrom = aside != 0f ? Centre.y : asideFrom;
                isStopped = false;
            }
            if (aside == 0f)
            {
                return stick;
            }
            Vector2 over = new Vector2(Mathf.Sign(aside), 0f);
            aside = Mathf.MoveTowards(aside, 0f, config.SideSpeed * dt);
            return over;
        }

        private bool CanGoRound(float ceiling)
        {
            if (age - lookedRound > LookRound || lookedRound < 0f)
            {
                canGoRound = probe.IsWayRound(Centre, towards, ceiling);
                lookedRound = age;
            }
            return canGoRound;
        }

        /// <summary>Notices when pushing on leads nowhere, and then stays put instead of trembling.</summary>
        private void Notice(Vector2 stick, float moved, float share, float dt)
        {
            bool isPushing = stick.magnitude > config.StickThreshold && !IsSettling && !isTurning;
            watchAge += dt;
            if (!isPushing || watchedStick.magnitude < config.StickThreshold || Vector2.Angle(stick, watchedStick) > 35f || Vector2.Dot(speed, stick) < 0f)
            {
                // just pushed that way: only from here on does it count
                watchAge = 0f;
                watched = Centre;
                watchedStick = stick;
            }
            if (!isPushing)
            {
                pushedFor = 0f;
            }
            else if (isStopped || speed == Vector2.zero)
            {
                pushedFor += dt;
            }
            if (watchAge < Watch)
            {
                return;
            }
            bool isStuck = isPushing && !isStopped && (Centre - watched).magnitude < 0.25f * config.SideSpeed * share * stick.magnitude * watchAge;
            if (isStuck && age > config.SettleSeconds + Watch)
            {
                isStopped = true;
                stoppedBy = stick;
                speed = Vector2.zero;
            }
            else if (!isStuck && !isStopped)
            {
                pushedFor = 0f;
            }
            watchAge = 0f;
            watched = Centre;
        }
    }
}
