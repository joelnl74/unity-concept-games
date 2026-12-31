using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Walls, edges and low obstacles: when the traverse button means one of those, and what the body does on them. Anything solid
    /// and steep is a wall, see WallProbe; nothing has to be placed for it.
    /// Where exactly it goes is worked out by ClimbMotor, MantlePath and VaultPath; the numbers are in ClimbConfig.
    /// </summary>
    public partial class OrangutanController
    {
        private const float VaultLookEvery = 0.05f;     // s, only for the prompt; a press looks for itself
        private const float LeastVaultSpeed = 3.6f;     // m/s, slower than this it would hang in the air over the obstacle
        private const float ExitEarly = 0.86f;          // of a climb over a lip, when the player already wants to go on

        private readonly MantlePath mantle = new MantlePath();
        private readonly VaultPath vault = new VaultPath();
        private ClimbMotor climbMotor;
        private Collider wallFound, wallBelow;          // to take hold of, and the one under the edge in front of its feet
        private Vector3 wallPoint, wallNormal, releasedPoint, releasedNormal;
        private bool isEdgeFound;                       // wallPoint is on an edge without a wall under it
        private Vector3 hangCentre, hangTowards, hangEdge;      // when it climbs down over that edge
        private ObstacleInfo above, obstacle;
        private Vector3 moving, lipPoint;               // speed while climbing or on the way over something, m/s
        private Vector2 rawStick;
        private float crest;                            // of the obstacle, m above the feet
        private float releasedWallAt = -10f, stickSide = 1f, lookedAbove = -10f, lookedAhead = -10f, lookedDown = -10f;
        private bool canClimbUp, canVault, canClimbDown;

        private ClimbConfig Climbs => tuning.Climb;
        private ClimbMotor Motor => climbMotor ??= new ClimbMotor(Climbs, Size);

        /// <summary>What the traverse button does here instead of going for a hold or jumping. The prompt says the same.</summary>
        public TraverseOffer Offer { get; private set; }
        /// <summary>Where that happens, in the world.</summary>
        public Vector3 OfferPoint { get; private set; }
        /// <summary>The drop button takes it backwards over the edge in front of its feet.</summary>
        public bool CanClimbDown => canClimbDown && State == ApeState.Ground;
        /// <summary>That edge.</summary>
        public Vector3 DownPoint => hangEdge;
        /// <summary>Away from the wall it is on, smoothed.</summary>
        public Vector3 WallNormal => State == ApeState.Climb ? Motor.Normal : Vector3.up;
        /// <summary>How fast that wall moves itself, m/s.</summary>
        public Vector3 WallVelocity => State == ApeState.Climb ? Motor.SupportVelocity : Vector3.zero;
        /// <summary>What it is on: the collider that is nearest.</summary>
        public Transform WallSupport => State == ApeState.Climb ? Motor.Support : null;
        /// <summary>Hands on a top edge.</summary>
        public bool IsHanging => State == ApeState.Climb && Motor.IsHanging;
        public bool IsAtEdge => State == ApeState.Climb && Motor.IsAtEdge;
        /// <summary>Hanging from an edge with nothing to climb above it.</summary>
        public bool IsAtTop => State == ApeState.Climb && Motor.IsAtTop;
        /// <summary>Casts for climbing since it was last set to zero. For tests.</summary>
        public int ClimbCasts { get => Motor.Probe.Casts; set => Motor.Probe.Casts = value; }
        public bool IsHeldBack => State == ApeState.Climb && Motor.IsHeldBack;
        /// <summary>Where the hands are on the way over a lip or an obstacle.</summary>
        public Vector3 LedgePoint => State == ApeState.Mantle && mantle.IsAlive ? mantle.Lip : State == ApeState.Vault ? vault.Hand : Centre;
        /// <summary>0 to 1 through a climb over a lip or a vault.</summary>
        public float MoveShare => State == ApeState.Mantle ? mantle.Share : State == ApeState.Vault ? vault.Share : 0f;

        private bool IsOnPath => State == ApeState.Climb || State == ApeState.Mantle || State == ApeState.Vault;

        // ------------------------------------------------------------------ what the button does
        /// <summary>After the holds are known: whether a wall, a lip or an obstacle comes first. Then there is no target any more.</summary>
        private void FindOffer()
        {
            if (Climbs == null)
            {
                return;     // said when it started
            }
            Offer = TraverseOffer.None;
            wallFound = null;
            canClimbDown = IsEdgeAhead();
            switch (State)
            {
                case ApeState.Ground:
                case ApeState.Flop:
                    if (FindClimb(MoveInput.sqrMagnitude > 0.05f ? Climbs.ReachOnFoot : Climbs.ReachStanding))
                    {
                        Take(TraverseOffer.Climb, wallPoint);
                    }
                    else if (IsVaultAhead(isPressed: false) && !IsHoldFirst())
                    {
                        Take(TraverseOffer.Vault, obstacle.Edge);
                    }
                    break;
                case ApeState.Air:
                    if (!leapt && !climbingOver && !CartTargeted && FindClimb(Climbs.ReachInAir))
                    {
                        Take(TraverseOffer.Climb, wallPoint);
                    }
                    break;
                case ApeState.Climb:
                    if (Motor.IsAtTop && !IsGoingOnTo(Target) && CanClimbUp(Motor.Edge, Motor.Towards))
                    {
                        Take(TraverseOffer.ClimbUp, lipPoint);
                    }
                    break;
                case ApeState.Swing:
                    if (Hold != null && (Hold.Actions & GripActions.Mantle) != 0 && !CartTargeted && IsSlowEnoughToClimbUp() && CanClimbUp(HoldPoint, LipInward()))
                    {
                        Take(TraverseOffer.ClimbUp, lipPoint);
                    }
                    break;
            }
        }

        /// <summary>From an edge: the stick points along it to this hold, so the button means that and not the roof above.</summary>
        private bool IsGoingOnTo(Grip next)
        {
            return next != null && Mathf.Abs(ClimbStick().x) > Climbs.StickThreshold && IsPushingTo(Vector3.ProjectOnPlane(TargetPoint - Centre, Vector3.up).normalized);
        }

        private void Take(TraverseOffer offer, Vector3 at)
        {
            Offer = offer;
            OfferPoint = at;
            Target = null;
        }

        private bool FindClimb(float reach)
        {
            bool isPushing = MoveInput.sqrMagnitude > 0.05f;
            Vector3 want = isPushing ? MoveInput.normalized : Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            bool isInAir = State == ApeState.Air;
            isEdgeFound = false;
            bool isFound = Motor.Probe.FindWall(Centre, want, reach, !isInAir, out wallPoint, out wallNormal, out wallFound);
            if (!isFound && isInAir && (Target == null || isPushing && !game.AttemptLive))
            {
                isFound = isEdgeFound = Motor.Probe.FindLedge(Centre, want, reach, out wallPoint, out wallNormal, out wallFound);
            }
            if (!isFound || IsWallReleased())
            {
                wallFound = null;
                return false;
            }
            // a hold that is there as well wins, unless the player runs right into this wall. In the middle of the stunt always
            float distance = Vector3.ProjectOnPlane(wallPoint - Centre, Vector3.up).magnitude;
            if (Target != null && (game.AttemptLive || !isPushing || distance > Climbs.SureReach))
            {
                wallFound = null;
            }
            return wallFound != null;
        }

        /// <summary>The wall it just let go of. One across from it or round the corner is another wall.</summary>
        private bool IsWallReleased()
        {
            return Time.time - releasedWallAt < Climbs.IgnoreReleased && Vector3.Dot(wallNormal, releasedNormal) > 0.5f
                && Mathf.Abs(Vector3.Dot(wallPoint - releasedPoint, releasedNormal)) < 1f;
        }

        /// <summary>Stands at an edge with a wall below it. Looks a few times a second.</summary>
        private bool IsEdgeAhead()
        {
            if (Carried != null || State != ApeState.Ground || GroundedTime < 0.1f)
            {
                return false;
            }
            if (Time.time - lookedDown < Climbs.LookAgain)
            {
                return canClimbDown;
            }
            lookedDown = Time.time;
            // standing still it stays the edge it walked up to
            Vector3 way = MoveInput.sqrMagnitude > 0.05f ? MoveInput.normalized : canClimbDown ? -hangTowards : Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            return Motor.Probe.FindWayDown(transform.position, way, out hangCentre, out hangTowards, out hangEdge, out wallBelow);
        }

        /// <summary>The hold it would go for lies about the way it runs, so the player means that one.</summary>
        private bool IsHoldAhead()
        {
            if (Target == null)
            {
                return false;
            }
            Vector3 to = Vector3.ProjectOnPlane(TargetPoint - Centre, Vector3.up);
            return to.magnitude < 1.2f || Vector3.Angle(to, MoveInput) < Climbs.VaultHoldAngle;
        }

        /// <summary>The hold comes before the end of the vault. One further on can be taken after it, so the obstacle wins.</summary>
        private bool IsHoldFirst()
        {
            const float Beyond = 0.8f;      // m behind the obstacle, where it is on its feet again
            return IsHoldAhead() && Vector3.Dot(TargetPoint - obstacle.Edge, obstacle.Over) < obstacle.Thickness + Beyond;
        }

        private bool IsVaultAhead(bool isPressed)
        {
            Vector3 flat = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
            float speed = flat.magnitude;
            if (State != ApeState.Ground || CarriesHeavy || speed < Climbs.VaultFromSpeed || Vector3.Dot(flat, MoveInput) < 0.6f * speed * MoveInput.magnitude || MoveInput.sqrMagnitude < 0.1f)
            {
                return canVault = false;
            }
            if (!isPressed && Time.time - lookedAhead < VaultLookEvery)
            {
                return canVault;
            }
            lookedAhead = Time.time;
            float ahead = Climbs.VaultAhead.x + Climbs.VaultAhead.y * speed;
            canVault = VaultQuery.Find(transform.position, flat, ahead, VaultSpeed(speed), Tuning.Gravity, Size, Climbs, out obstacle, out crest);
            return canVault;
        }

        private float VaultSpeed(float running) => Mathf.Max(running * Climbs.VaultKeeps, LeastVaultSpeed);

        /// <summary>Looks for room above a lip, but not in every frame.</summary>
        private bool CanClimbUp(Vector3 lip, Vector3 inward)
        {
            lipPoint = lip;
            if (CarriesHeavy)
            {
                return false;
            }
            if (Time.time - lookedAbove >= Climbs.LookAgain)
            {
                lookedAbove = Time.time;
                canClimbUp = inward != Vector3.zero && FindRoomAbove(lip, inward, Size, out above);
            }
            return canClimbUp;
        }

        /// <summary>Straight above the hands, or else a little to one side: a chimney or the wall of the next roof may be in the way.</summary>
        public static bool FindRoomAbove(Vector3 lip, Vector3 inward, BodySize body, out ObstacleInfo found)
        {
            const float Aside = 0.38f;
            Vector3 side = Vector3.Cross(Vector3.up, inward).normalized * Aside;
            return IsRoom(lip, inward, body, out found) || IsRoom(lip + side, inward, body, out found) || IsRoom(lip - side, inward, body, out found);
        }

        private static bool IsRoom(Vector3 lip, Vector3 inward, BodySize body, out ObstacleInfo found)
        {
            if (!LandingQuery.Above(lip, inward, body, out found))
            {
                return false;
            }
            // the end of a post or of a trunk in the middle of its crown is no place to stand
            const float Beside = 0.42f;
            Vector3 feet = (found.Top.IsFree ? found.Top.Feet : found.Behind.Feet) + Vector3.up * 0.3f, across = Vector3.Cross(Vector3.up, inward).normalized;
            int solid = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = i == 0 ? inward : i == 1 ? -inward : i == 2 ? across : -across;
                if (Physics.Raycast(feet + way.normalized * Beside, Vector3.down, 0.7f, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    solid++;
                }
            }
            return solid >= 2;
        }

        /// <summary>From the hold in its hand over the edge: away from its wall, or else square to the bar on the side the player points to.</summary>
        private Vector3 LipInward()
        {
            if (Hold.SurfaceNormal != Vector3.zero)
            {
                return -Hold.SurfaceNormal;
            }
            Vector3 way = MoveInput.sqrMagnitude > 0.05f ? MoveInput.normalized : Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            if (!Hold.IsSpan)
            {
                return way;
            }
            Vector3 square = Vector3.Cross(Vector3.up, Hold.End - Hold.Start).normalized;
            return Vector3.Dot(square, way) < 0f ? -square : square;
        }

        /// <summary>The next hold comes first; only somebody who hangs still and pushes on over the edge means the roof.</summary>
        private bool IsSlowEnoughToClimbUp()
        {
            float speed = (swing.Velocity - HoldVelocity).magnitude;
            return Target == null ? speed < Climbs.MantleBelowSpeed : !game.AttemptLive && speed < Climbs.MantleStillSpeed && IsPushingTo(LipInward());
        }

        private bool IsPushingTo(Vector3 way) => Vector3.Dot(MoveInput, way) > 0.6f;

        /// <summary>The button on the ground: true when it was used for a wall or an obstacle.</summary>
        private bool PressOnGround()
        {
            if (Climbs == null)
            {
                return false;
            }
            if (Offer == TraverseOffer.Climb && wallFound != null)
            {
                if (CarriesHeavy)
                {
                    // it wants to, looks at what it carries and stays where it is
                    game.Feedback.TooHeavy();
                    game.Hud.Hint(game.Rules.TooHeavyText, 2.2f, HudAction.Interact);
                    return true;
                }
                StartClimb(wallFound, wallNormal, wallPoint);
                return true;
            }
            if (IsVaultAhead(isPressed: true) && !IsHoldFirst())
            {
                StartVault();
                return true;
            }
            return false;
        }

        private bool PressInAir()
        {
            if (Offer != TraverseOffer.Climb || CarriesHeavy || wallFound == null)
            {
                return false;
            }
            StartClimb(wallFound, wallNormal, wallPoint);
            return true;
        }

        private bool PressOnHold()
        {
            if (Offer != TraverseOffer.ClimbUp)
            {
                return false;
            }
            Vector3 lip = HoldPoint;
            Grip from = Hold;
            Detach();
            lastHold = from;
            releasedAt = lip;
            StartMantle(from.transform, lip);
            return true;
        }

        private void PressOnWall()
        {
            if (StateTime < Climbs.ReleaseGuard)
            {
                return;     // the press stays in the buffer
            }
            jumpQueued = -1f;
            Vector2 stick = ClimbStick();
            if (Offer == TraverseOffer.ClimbUp && stick.y > -Climbs.StickThreshold)
            {
                StartMantle(Motor.Support, lipPoint);
            }
            else if (Target != null)
            {
                Grip next = Target;
                Vector3 spot = TargetPoint;
                game.Feedback.Release(Centre + Vector3.up * 0.4f, moving, false);
                LeaveWall(moving);
                StartReach(next, spot, 0f);
            }
            else if (stick.y < -Climbs.StickThreshold || Mathf.Abs(stick.x) > Climbs.StickThreshold)
            {
                LeapOff(stick);
            }
            else
            {
                Motor.Heave();
            }
        }

        private void LeapOff(Vector2 stick)
        {
            Vector3 leap = Climbs.Leap, carry = Motor.SupportVelocity;
            Vector3 velocity = carry - Motor.Towards * leap.x + Vector3.up * leap.y + Motor.Along * (Mathf.Clamp(stick.x, -1f, 1f) * leap.z);
            game.Feedback.Release(Centre + Motor.Towards * Climbs.BodyGap, velocity, true);
            LeaveWall(velocity);
            Vector3 away = Vector3.ProjectOnPlane(velocity - carry, Vector3.up);
            Facing = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------ on a wall or trunk
        /// <summary>Takes hold of a wall from wherever the body is.</summary>
        private void StartClimb(Collider wall, Vector3 normal, Vector3 point)
        {
            bool wasOnPath = IsOnPath;
            if (State == ApeState.Swing || wasOnPath)
            {
                LetBodyGo();
            }
            jumpQueued = -1f;
            HandSide = Carried != null ? -1 : -pose.LastHand;
            pose.LastHand = HandSide;
            Vector3 velocity = wasOnPath ? Vector3.zero : Body.linearVelocity;
            float away = Vector3.ProjectOnPlane(point - Centre, Vector3.up).magnitude;
            Vector3 passing = velocity - ClimbMotor.VelocityOf(wall, point);
            if (isEdgeFound && wall == wallFound)
            {
                Motor.TakeEdge(wall, Centre, point, normal, passing);
            }
            else
            {
                Motor.Take(wall, Centre, normal, point, passing, 1.2f * away + 0.1f);
            }
            moving = velocity;
            HoldBody();
            lastHold = null;
            leapt = false;
            lookedAbove = -10f;
            capsule.height = standHeight;
            Enter(ApeState.Climb);
            game.Feedback.Grab(point + Vector3.up * 0.5f, Vector3.ClampMagnitude(velocity, 4f), false);
        }

        /// <summary>The stick as seen by the climber: right and up. Up is always up; sideways goes by the picture.</summary>
        private Vector2 ClimbStick()
        {
            if (ExternalInput)
            {
                // a direction in the world. Nearly at the wall is straight up, or it would screw itself up a round trunk
                Vector2 way = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(MoveInput, Motor.Along), Vector3.Dot(MoveInput, Motor.Towards)), 1f);
                return Mathf.Abs(way.x) < 0.5f * Mathf.Abs(way.y) ? new Vector2(0f, way.y) : way;
            }
            // looking along the wall there is no left and right; then it stays what it was
            float side = Vector3.Dot(Vector3.Cross(Vector3.up, game.Cam.Forward).normalized, Motor.Along);
            if (Mathf.Abs(side) > 0.35f || rawStick.sqrMagnitude < 0.01f && Mathf.Abs(side) > 0.05f)
            {
                stickSide = Mathf.Sign(side);
            }
            return new Vector2(rawStick.x * stickSide, rawStick.y);
        }

        private void Climb(float dt)
        {
            if (!Motor.IsAlive)
            {
                // it broke, folded away or was removed: it falls at once, with the speed it had
                LeaveWall(moving);
                return;
            }
            Motor.Follow(dt);
            Vector2 stick = ClimbStick();
            bool isGroundBelow = IsGroundBelow(out float ground);
            if (stick.y < -Climbs.StickThreshold && StateTime > Climbs.ReleaseGuard && isGroundBelow && Centre.y - ground < CentreHeight + 0.12f)
            {
                StepOff();
                return;
            }
            if (stick.y > Climbs.StickThreshold && !Motor.IsSettling && Motor.IsAtTop && CanClimbUp(Motor.Edge, Motor.Towards))
            {
                StartMantle(Motor.Support, lipPoint);
                return;
            }
            Vector3 before = Motor.Centre;
            bool wasAtTop = Motor.IsAtTop;
            float lowest = isGroundBelow ? ground + Climbs.FootRoom : SunkHeight + CentreHeight + 0.05f;      // over water it stays above it
            if (!Motor.Step(stick, Carried != null ? Climbs.OneHandShare : 1f, dt, lowest))
            {
                LeaveWall(moving);
                return;
            }
            if (Motor.IsAtTop && !wasAtTop)
            {
                lookedAbove = -10f;
            }
            Vector3 centre = Motor.Centre, carry = Motor.Carry;
            moving = (centre - before) / dt + Motor.SupportVelocity;
            Body.MovePosition(centre + carry * dt - Vector3.up * CentreHeight);
            Turn(Motor.Towards, dt, 420f);
        }

        /// <summary>Something to stand on, not a sill or a cornice.</summary>
        private bool IsGroundBelow(out float ground)
        {
            ground = 0f;
            Motor.Probe.Casts++;
            if (!Physics.SphereCast(Centre, 0.15f, Vector3.down, out RaycastHit hit, CentreHeight + 0.2f, Layers.World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.55f)
            {
                return false;
            }
            ground = hit.point.y;
            Vector3 along = Motor.Along * 0.2f, from = new Vector3(Centre.x, hit.point.y + 0.15f, Centre.z), out1 = Motor.Towards * -0.15f;
            Motor.Probe.Casts += 2;
            return Physics.Raycast(from + along + out1, Vector3.down, 0.35f, Layers.World, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(from - along + out1, Vector3.down, 0.35f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        private void StepOff()
        {
            Vector3 velocity = Vector3.ProjectOnPlane(moving, Vector3.up);
            LeaveWall(velocity);
            ungroundUntil = 0f;
        }

        /// <summary>Lets go of a wall or trunk and falls, with this world velocity.</summary>
        private void LeaveWall(Vector3 velocity)
        {
            isEdgeFound = false;
            releasedPoint = Centre + Motor.Towards * Climbs.BodyGap;
            releasedNormal = -Motor.Towards;
            releasedWallAt = Time.time;
            LetBodyGo();
            Body.linearVelocity = velocity;
            Enter(ApeState.Air);
        }

        // ------------------------------------------------------------------ over a lip
        private void StartMantle(Transform support, Vector3 lip)
        {
            LetBodyGo();
            mantle.Begin(support, transform.position, lip, above, Climbs);
            HoldBody();
            HandSide = Carried != null ? -1 : HandSide;
            lookedAbove = -10f;
            Enter(ApeState.Mantle);
            game.Audio.Play("jump", 0.35f, 0.1f);
        }

        /// <summary>Backwards over the edge in front of its feet, until it hangs from it.</summary>
        private void StartClimbDown()
        {
            LetBodyGo();
            mantle.BeginDown(wallBelow.transform, transform.position, hangCentre - Vector3.up * CentreHeight, hangEdge, hangTowards, Climbs);
            HoldBody();
            canClimbDown = false;
            jumpQueued = -1f;
            Enter(ApeState.Mantle);
            game.Audio.Play("jump", 0.25f, 0.1f);
        }

        private void Mantle(float dt)
        {
            if (!mantle.IsAlive)
            {
                LetBodyGo();
                Body.linearVelocity = moving;
                Enter(ApeState.Air);
                return;
            }
            Vector3 before = mantle.Feet;
            mantle.Advance(dt);
            Vector3 feet = mantle.Feet;
            moving = (feet - before) / dt;
            Body.MovePosition(feet);
            Turn(mantle.Inward, dt, 540f);
            if (mantle.IsDown)
            {
                if (mantle.IsDone)
                {
                    Body.position = feet;
                    transform.position = feet;
                    if (wallBelow == null)
                    {
                        LetBodyGo();
                        Enter(ApeState.Air);
                        return;
                    }
                    Vector3 lip = mantle.Lip, inward = mantle.Inward;
                    StartClimb(wallBelow, -inward, lip);
                }
                return;
            }
            bool isPushing = IsPushingTo(mantle.Inward);
            if (!mantle.IsDone && !(isPushing && mantle.Share > ExitEarly))
            {
                return;
            }
            Vector3 velocity = isPushing ? mantle.Inward * Climbs.MantleExitSpeed : Vector3.ClampMagnitude(Vector3.ProjectOnPlane(moving, Vector3.up), 0.6f);
            LetBodyGo();
            Body.position = feet;
            Body.linearVelocity = velocity + Vector3.down * 0.5f;
            ungroundUntil = 0f;
            peakY = feet.y;
            Enter(ApeState.Ground);
            lastHold = null;
            game.OnApeLanded(0f);
        }

        // ------------------------------------------------------------------ over something low
        private void StartVault()
        {
            jumpQueued = -1f;
            float speed = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up).magnitude;
            HandSide = Carried != null ? -1 : -HandSide;
            vault.Begin(transform.position, VaultSpeed(speed), CentreHeight, capsule.radius, HandSide, obstacle, crest, Climbs);
            moving = vault.Velocity;
            HoldBody();
            Enter(ApeState.Vault);
            Facing = Mathf.Atan2(vault.Over.x, vault.Over.z) * Mathf.Rad2Deg;
            game.Audio.Play("jump", 0.45f, 0.1f);
            game.Fx.Puff(transform.position, 3, 0.2f);
        }

        private void Vault(float dt)
        {
            vault.Advance(dt, Tuning.Gravity);
            moving = vault.Velocity;
            Body.MovePosition(vault.Feet);
            // people and the cart are solid again in its way: then it is an ordinary flight, and an ordinary bump
            bool isInTheWay = Physics.CheckSphere(vault.Feet + Vector3.up * CentreHeight + vault.Over * 0.25f, 0.28f, (1 << Layers.Cart) | (1 << Layers.Person), QueryTriggerInteraction.Ignore);
            if (!vault.IsDone && !isInTheWay)
            {
                return;
            }
            Vector3 feet = vault.Feet;
            LetBodyGo();
            Body.position = feet;
            Body.linearVelocity = moving;
            ungroundUntil = 0f;
            Enter(ApeState.Air);
        }

        // ------------------------------------------------------------------ the body
        /// <summary>From here on it is moved from step to step and nothing pushes it.</summary>
        private void HoldBody()
        {
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            capsule.enabled = false;
        }

        /// <summary>Back to ordinary physics, off whatever wall, lip or obstacle it was on. Keeps no speed.</summary>
        private void LetBodyGo()
        {
            Motor.Leave();
            Body.isKinematic = false;
            capsule.enabled = true;
            capsule.height = standHeight;
            ungroundUntil = Time.time + 0.12f;
        }

        /// <summary>Lets go without a leap: of a hold or a wall. At an edge it lets itself down over it, which is the same wish.</summary>
        public void PressDrop()
        {
            ForgetTraverse();
            if (State == ApeState.Swing)
            {
                LetGo(false);
            }
            else if (State == ApeState.Climb)
            {
                game.Feedback.Release(Centre + Vector3.up * 0.4f, moving, false);
                LeaveWall(moving * Tuning.DropKeeps);
            }
            else if (CanClimbDown && wallBelow != null)
            {
                StartClimbDown();
            }
            else if (OnFeet && Carried != null && Carried.Drink != null)
            {
                PutDown();      // Interact drinks it
            }
        }
    }
}
