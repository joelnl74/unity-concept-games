using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Moving on all fours: resting, walking, bounding, braking and turning. A clock says which limb should be on the ground, the
    /// controller says where the body is going to be, a cast finds the ground there. A limb on the ground stays in its place in
    /// the world until it lifts. Follows the body and never moves it. The torso is in OrangutanPose.GaitBody.cs.
    /// </summary>
    public partial class OrangutanPose
    {
        const float QuickLanding = 0.07f;       // s, for a limb that should be on the ground already
        const float HeelRate = 620f;            // degrees per second
        const float HintRate = 22f;             // per second
        static readonly Vector3 SoleFront = new Vector3(0f, -0.08f, 0.2f), SoleBack = new Vector3(0f, -SoleDown, -0.07f);      // from the ankle, of the model
        static readonly Vector3 ToeTop = new Vector3(0f, -0.035f, 0.2f);
        const float SoleSide = 0.05f;           // m, half as wide as the sole
        const float LeastEdge = 0.03f;          // m, less than that between toes and heel is no step
        const float HeelTouch = 0.03f;          // m, a heel over the step behind it by less goes forward
        const float LookOver = 0.08f;           // s, how long before an edge a foot starts to rise
        const float RaiseRate = 3f, LowerRate = 1.5f;       // m/s, over an edge and down again
        const float FlatRate = 700f;            // degrees per second
        const float TreadUp = 0.05f;            // m over the ground, where the front of a step is felt for
        readonly float[] footRaise = new float[Limbs - Hands], footFlat = new float[Limbs - Hands];
        readonly Vector3[] footWas = new Vector3[Limbs - Hands];       // where the pose had it a frame ago; zero when it stood
        const float FlatHeel = 2.5f;            // down a slope the ground behind is higher, and the heel does not have to rise: not at all from 1 in this
        const float FootLands = 0.97f;          // times the length of the leg: a foot on the move never lands with a straight knee
        const float StepUpRate = 2.4f;            // m/s
        const float LandRate = 24f;             // per second
        const float RealFall = 2.5f;            // m/s: coming down faster than this it gathers itself, a hop off a kerb does not count
        const float RealJump = 0.7f;            // times the speed of a jump: going up slower than this it only bumped into a kerb, and runs on
        const float StrideRate = 14f;           // per second, for how far the limbs reach
        const float LongestWait = 0.05f;        // s, for a limb at speed that has to get up onto an edge before it lands
        const float FoldSpeed = 3f;             // m/s, an arm or leg gets shorter no faster than this on its way to the ground
        const float LastLook = 0.09f;           // s before it lands, from when on a limb at speed keeps to the ground that is really under it
        const float LandsWithin = 8f;           // degrees, a limb that still has further to turn does not land yet
        const float TooFar = 1.12f;             // times its length: even a limb that has to wait for its turn lets go now

        readonly GaitClock clock = new GaitClock();
        readonly GaitLimb[] steps = { new GaitLimb(), new GaitLimb(), new GaitLimb(), new GaitLimb() };

        bool isOnGround, isMoving, isBounding, isBlocked, isBraking, hasStick;
        float blockedFor, cycle, groundedFor, yawRate, lastFacing, brake, wantedSpeed;
        Vector3 groundSpeed, strideSpeed, lastPlace;     // strideSpeed follows slowly: at the edge of a kerb the body stops short for a moment, and no limb may jump because of that

        /// <summary>The gait is drawing the orangutan: on the ground, and for the moments just before landing and after a kerb.</summary>
        public bool IsOnGround => isOnGround;
        /// <summary>Hands land first and both feet follow, instead of walking.</summary>
        public bool IsBounding => isOnGround && isMoving && isBounding;
        /// <summary>0 to 1 through a stride.</summary>
        public float StridePhase => clock.Phase;
        /// <summary>Hands and feet on the ground right now.</summary>
        public int Supports
        {
            get
            {
                int count = 0;
                foreach (var contact in contacts)
                {
                    count += contact.IsPlanted ? 1 : 0;
                }
                return count;
            }
        }

        /// <summary>
        /// The spot of a limb that may not move while it is planted, as it is drawn: the knuckles, or the tip of the toes, round
        /// which the heel comes up. World space.
        /// </summary>
        public Vector3 Standing(Limb limb)
        {
            int n = (int)limb;
            var spot = n < Hands ? Spot(n, isOpen[n] ? HandUse.Palm : HandUse.Knuckles, 0f) : new Vector3(0f, -SoleDown, ToeTip);
            return End(n).position + model.rotation * turnNow[n] * spaceRest[n] * spot;
        }

        // ------------------------------------------------------------------ when
        /// <summary>
        /// Whether to draw it on the ground. That starts a moment before it lands, so that hands and feet reach for the ground,
        /// and goes on over a kerb, which the capsule falls off for a few frames.
        /// </summary>
        bool BelongsOnGround(ApeState state)
        {
            if (!HasLimbEnds || !hasSpine || Within(tumbleAt, Tumble))
            {
                return false;
            }
            switch (state)
            {
                case ApeState.Ground:
                    return true;
                case ApeState.Flop:
                    return !game.Feedback.IsOn(Moment.HardLanding, Feel.Body);
                case ApeState.Air:
                    float falls = -ape.Velocity.y;
                    bool isStepping = isOnGround && falls > -RealJump * ape.Tuning.JumpSpeed && ape.StateTime < motion.StepDownSeconds;
                    float reach = Mathf.Max(isStepping ? motion.ProbeDown : 0f, falls > 1f ? falls * motion.LandReachSeconds : 0f);
                    return reach > 0f && !Within(missAt, MissTime)
                        && GaitGround.Below(transform.position + Vector3.up * 0.3f, 0.3f + reach, out var hit) && hit.collider.gameObject.layer != Layers.Cart;
                default:
                    return false;
            }
        }

        void EnterGround(Quaternion facing)
        {
            for (int n = 0; n < Limbs; n++)
            {
                steps[n].Go(GaitStep.Free);
            }
            lastFacing = ape.Facing;
            lastPlace = transform.position;
            strideSpeed = Vector3.ProjectOnPlane(ape.Velocity - ape.GroundVelocity, Vector3.up);
            yawRate = brake = blockedFor = upright = 0f;
            groundedFor = -smoothVel.y > RealFall ? 0f : motion.GatherSeconds;
            isMoving = isBraking = isBlocked = false;
            isBodyNew = true;
            EndAct(isFirst: true);
            if (-smoothVel.y > RealFall)
            {
                VaryLanding();
            }
        }

        /// <summary>The feet push off: they stay behind for a moment while the body already leaves.</summary>
        void LeaveGround()
        {
            for (int n = 0; n < Limbs; n++)
            {
                if (contacts[n].IsPlanted)
                {
                    contacts[n].Release(n < Hands ? motion.PushOffHandSeconds : motion.PushOffSeconds);
                }
                steps[n].Go(GaitStep.Free);
            }
            // the other states draw the body round the middle of the capsule; go there from where it is now
            shift = visual.localPosition - Vector3.up * Pivot - trail;
            EndAct(isFirst: true);
            seated = nibble = 0f;
            actLook = actTurn = Vector3.zero;
            actRise = 0f;
        }

        // ------------------------------------------------------------------ every frame
        void PoseGait(Quaternion facing, float k, float t, float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            if (dt <= 0f)
            {
                return;
            }
            groundedFor += dt;
            ReadMotion(facing, dt);
            UpdateRest(dt);
            UpdateClock(dt);
            PoseGaitBody(facing, k, t, dt);
            for (int n = 0; n < Limbs; n++)
            {
                DriveLimb(n, facing, k, t, dt);
            }
        }

        void ReadMotion(Quaternion facing, float dt)
        {
            groundSpeed = Vector3.ProjectOnPlane(ape.Velocity - ape.GroundVelocity, Vector3.up);
            hasStick = ape.enabled && ape.MoveInput.sqrMagnitude > 0.01f;
            wantedSpeed = hasStick ? Mathf.Min(1f, ape.MoveInput.magnitude) * ape.RunLimit : 0f;

            // pushing against a wall: the stick says run, but nothing moves
            float travelled = Vector3.ProjectOnPlane(transform.position - lastPlace - ape.GroundVelocity * dt, Vector3.up).magnitude / dt;
            lastPlace = transform.position;
            blockedFor = hasStick && travelled < 0.25f * wantedSpeed ? blockedFor + dt : 0f;
            isBlocked = blockedFor > 0.2f;
            if (isBlocked)
            {
                hasStick = false;
                wantedSpeed = 0f;
                groundSpeed = Vector3.zero;
            }
            strideSpeed = Vector3.Lerp(strideSpeed, groundSpeed, 1f - Mathf.Exp(-StrideRate * dt));

            float turned = Mathf.DeltaAngle(lastFacing, ape.Facing) / dt;
            lastFacing = ape.Facing;
            yawRate = Mathf.Lerp(yawRate, Mathf.Clamp(turned, -720f, 720f), 1f - Mathf.Exp(-30f * dt));

            isBraking = ape.enabled && !hasStick && groundSpeed.magnitude > 0.6f;
            float hard = isBraking ? Mathf.InverseLerp(0.6f, 3.5f, groundSpeed.magnitude) : 0f;
            brake = Mathf.MoveTowards(brake, hard, dt / (hard > brake ? 0.07f : 0.16f));
        }

        void UpdateClock(float dt)
        {
            float speed = groundSpeed.magnitude, pace = Mathf.Max(speed, Mathf.Abs(yawRate) * Mathf.Deg2Rad * motion.PivotRadius);
            pace = Mathf.Max(pace, Mathf.Min(wantedSpeed, 0.5f * motion.WalkSpeed));
            bool wasMoving = isMoving;
            isMoving = ape.enabled && pace > (isMoving ? 0.12f : 0.2f);

            float fastest = Mathf.Max(speed, wantedSpeed);
            isBounding = !ape.CarriesHeavy && fastest > (isBounding ? motion.WalkFromSpeed : motion.BoundFromSpeed);
            cycle = GaitClock.CycleSeconds(Mathf.Max(pace, Mathf.Min(wantedSpeed, 0.6f * ape.RunLimit)), ape.Tuning.RunSpeed, motion);
            if (!isMoving)
            {
                return;
            }
            if (!wasMoving)
            {
                // landing while running: the hands are just about to touch. Otherwise it starts with a push of the feet
                bool isLanding = isBodyNew && speed > motion.WalkFromSpeed;
                clock.Start(isLanding ? 1f - QuickLanding / cycle : isBounding ? motion.StartPhase.y : motion.StartPhase.x, isBounding ? 1f : 0f);
            }
            clock.Advance(dt, cycle, isBounding ? 1f : 0f, motion.GaitChangeSeconds);
            // lead with the inside hand; only while both hands are in the air, so that no planted one is affected
            if (clock.Phase > motion.BoundHandStance + 2f * motion.BoundLead && Mathf.Abs(yawRate) > 80f)
            {
                clock.IsMirrored = yawRate > 0f;
            }
        }

        // ------------------------------------------------------------------ one hand or foot
        void DriveLimb(int n, Quaternion facing, float k, float t, float dt)
        {
            var step = steps[n];
            step.Age += dt;
            bool isOwn = step.Step == GaitStep.Planted && contacts[n].Planting == step.Planting;
            if (contacts[n].IsPlanted && !isOwn)
            {
                step.Go(GaitStep.Free);     // planted by somebody else, who also has to let go
                return;
            }
            if (step.Step == GaitStep.Planted && !contacts[n].IsPlanted)
            {
                step.Go(GaitStep.Free);     // let go by somebody else
            }
            if (n < Hands && IsHandBusy(n))
            {
                contacts[n].Clear();
                step.Go(GaitStep.Free);
                PoseFreeHand(n, k, t);
                return;
            }
            clock.Timing(n, motion, out float lands, out float stance);
            float since = clock.Since(lands), speed = groundSpeed.magnitude;
            float travel = n < Hands ? motion.HandTravel : motion.FootTravel;
            if (speed > 0.1f)
            {
                stance = Mathf.Min(stance, travel / (speed * cycle));
            }
            if (step.Step == GaitStep.Free)
            {
                Lift(n, facing);
            }
            if (step.Step == GaitStep.Planted)
            {
                if (contacts[n].IsPlanted && !HasToLift(n, since, stance))
                {
                    HoldLimb(n, facing, isMoving && !isBraking ? since / stance : 0f, dt);
                    return;
                }
                step.IsEarly = isMoving && since < stance;
                Lift(n, facing);
            }
            Swing(n, facing, since, stance, travel, dt);
        }

        bool HasToLift(int n, float since, float stance)
        {
            var step = steps[n];
            var contact = contacts[n];
            contact.Resolve(out var point, out var normal, out var direction);
            float pull = Pull(n, contact.Use, contact.HeelDegrees, point, normal, direction);
            bool isPulled = pull > (n < Hands ? motion.HandOverreach : motion.FootOverreach);
            if (isPulled && (isMoving || pull > TooFar))
            {
                return true;
            }
            float turned = Mathf.Abs(Mathf.DeltaAngle(ape.Facing + TurnOut(n), Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg));
            if (isMoving)
            {
                return step.Age >= motion.LeastStance && !isBraking && (since >= stance || turned > motion.PivotTurn);
            }
            // standing: at most two at a time, a hand with the foot of the other side
            int other = 3 - n;
            for (int i = 0; i < Limbs; i++)
            {
                if (i != n && i != other && steps[i].Step == GaitStep.Swinging)
                {
                    return false;
                }
            }
            var off = Vector3.ProjectOnPlane(point - (transform.position + Quaternion.Euler(0f, ape.Facing, 0f) * Usual(n)), Vector3.up);
            bool isFlat = n < Hands && contact.Use == HandUse.Palm && step.Age > 2f * Slap;       // after a slap it goes back to its knuckles
            return isPulled || isFlat || step.Age > motion.StepSeconds && (off.magnitude > motion.StepDistance || turned > motion.StepTurn);
        }

        /// <summary>How long the arm or leg has to be to touch this, times its length.</summary>
        float Pull(int n, HandUse use, float heel, Vector3 point, Vector3 normal, Vector3 direction)
        {
            Reach(n, use, heel, point, normal, direction, out var joint, out _);
            return (joint - Shaft(n).T.position).magnitude / BoneLength(n);
        }

        void HoldLimb(int n, Quaternion facing, float done, float dt)
        {
            var step = steps[n];
            step.Heel = n < Hands ? 0f : Mathf.MoveTowards(step.Heel, motion.HeelLift * Mathf.Clamp01(1f + slope * FlatHeel) * Ease(0.5f, 1f, done), HeelRate * dt);
            contacts[n].HeelDegrees = step.Heel;
            contacts[n].Resolve(out var point, out _, out _);
            TurnHint(n, facing, point, dt);
            contacts[n].Hint = step.Hint;
        }

        /// <summary>Starts a swing exactly where the limb is now.</summary>
        void Lift(int n, Quaternion facing)
        {
            var step = steps[n];
            var contact = contacts[n];
            Vector3 joint;
            Quaternion turn;
            bool wasPlanted = step.Step == GaitStep.Planted && contact.IsPlanted;
            if (wasPlanted)
            {
                contact.Resolve(out var point, out var normal, out var direction);
                Reach(n, contact.Use, contact.HeelDegrees, point, normal, direction, out joint, out turn);
            }
            else
            {
                joint = model.TransformPoint(jointNow[n]);
                turn = model.rotation * turnNow[n] * spaceRest[n];
                step.IsEarly = false;
                step.Heel = 0f;
                step.Hint = DrawnHint(n);
            }
            if (wasPlanted)
            {
                contact.Clear();            // somebody else's fades out by itself, over the swing
            }
            var back = Quaternion.Inverse(facing);
            step.Go(GaitStep.Swinging);
            step.From = back * (joint - transform.position);
            step.FromTurn = back * turn;
        }

        void Swing(int n, Quaternion facing, float since, float stance, float travel, float dt)
        {
            var step = steps[n];
            bool isHand = n < Hands;
            step.IsEarly &= since < stance;
            float left = (1f - since) * cycle;
            if (!isMoving)
            {
                left = Mathf.Min(step.Left - dt, motion.StepSeconds);
            }
            else if (since < stance && !step.IsEarly)
            {
                left = Mathf.Min(step.Left - dt, QuickLanding);
            }
            if (isBraking && isHand)
            {
                left = Mathf.Min(left, Mathf.Min(step.Left - dt, motion.BrakeStepSeconds));
            }
            if (isMoving && (!isBounding || !isHand) && step.Progress > 0.98f && left > 3f * dt)
            {
                Lift(n, facing);        // it found nothing to stand on in time: that was one step, this is the next
            }
            step.Left = left;
            bool isGround = Landing(n, Mathf.Max(left, 0f), stance * cycle, travel, out var target);
            if (step.HasLand)
            {
                // walking, up and down no faster than a leg can fold when a kerb comes in the way; at speed there is no time for that
                float level = step.Land.y, most = isMoving ? StepUpRate + 2f * Mathf.Max(0f, groundSpeed.magnitude - motion.WalkSpeed) : 100f;
                // a foot that is due but cannot reach the ground yet keeps its place on it until the body is close enough. A place
                // that goes along with the body would stay out of reach, as down a slope
                bool isWaiting = !isHand && isMoving && !isBraking && left <= 0f;
                step.Land = Vector3.Lerp(step.Land, target.Point, isWaiting ? 0f : 1f - Mathf.Exp(-LandRate * dt));
                if (isMoving && isBounding && left < LastLook
                    && GaitGround.Below(new Vector3(step.Land.x, level + motion.ProbeUp, step.Land.z), motion.ProbeUp + motion.ProbeDown, out var under))
                {
                    // next to an edge the wish may be on the road while the limb is already over the kerb
                    step.Land.y = Mathf.Lerp(level, under.point.y, 1f - Mathf.Exp(-LandRate * dt));
                }
                step.Land.y = Mathf.MoveTowards(level, step.Land.y, most * dt);
                step.LandNormal = Vector3.Slerp(step.LandNormal, target.Normal, 1f - Mathf.Exp(-LandRate * dt));
            }
            else
            {
                step.Land = target.Point;
                step.LandNormal = target.Normal;
                step.HasLand = true;
            }
            if (left <= 0f && isGround && ape.enabled && step.Behind <= LandsWithin)
            {
                if (GaitGround.Below(step.Land + Vector3.up * motion.ProbeUp, motion.ProbeUp + motion.ProbeDown, out var hit))
                {
                    target.Point = isHand ? hit.point : WithRoom(hit.point, target.Direction);
                    target.Normal = GaitGround.Tread(hit.normal);
                    target.Support = GaitGround.SupportOf(hit);
                }
                // where the ground is higher or lower than it was heading for, as at a kerb, it goes there first
                float edge = Mathf.Abs(step.Land.y - target.Point.y);
                bool isThere = !isMoving || edge < (isBounding ? 0.04f : 0.015f) || isBounding && left < -LongestWait;
                if (!isThere && isBounding)
                {
                    step.Land.y = Mathf.Lerp(step.Land.y, target.Point.y, 1f - Mathf.Exp(-2f * LandRate * dt));
                }
                target.Normal = step.LandNormal;
                // planted out of reach it would be pulled over the ground; it waits in the air until the body is close enough
                if (isThere && Pull(n, target.Use, 0f, target.Point, target.Normal, target.Direction) <= (isHand || !isMoving ? 1f : FootLands))
                {
                    target.Hint = step.Hint;
                    Plant((Limb)n, target, 0f);
                    step.Go(GaitStep.Planted);
                    step.Planting = contacts[n].Planting;
                    step.Heel = 0f;
                    step.IsEarly = false;
                    return;
                }
            }
            // however the time left changes, the limb goes on from where it is and is there in time
            step.Progress += (1f - step.Progress) * Mathf.Clamp01(dt / (Mathf.Max(left, 0f) + dt));
            float s = step.Progress, arc = Mathf.Sin(Mathf.PI * s);
            Reach(n, target.Use, 0f, step.Land, step.LandNormal, target.Direction, out var landJoint, out var landTurn);
            var back = Quaternion.Inverse(facing);
            var to = back * (landJoint - transform.position);
            if (!isHand && isMoving)
            {
                // seen from where the body will be when it lands. Seen from here it is a whole stride ahead, and uphill as high
                // as the belly: the leg would point there all the way
                Foresee(Mathf.Max(left, 0f), out var moved, out _, out _);
                float gone = Vector3.Dot(moved, facing * Vector3.forward);
                to -= back * moved + Vector3.up * (slope * gone);
            }
            // it leaves and arrives at the speed of the ground under the body, so nothing jerks at either end
            var ground = Vector3.ClampMagnitude(back * -strideSpeed * (step.Age + Mathf.Max(left, 0f)), isHand ? motion.FollowThrough : motion.FootFollowThrough);
            float s2 = s * s, s3 = s2 * s;
            var at = step.From * (2f * s3 - 3f * s2 + 1f) + to * (3f * s2 - 2f * s3) + ground * (2f * s3 - 3f * s2 + s);
            var lift = Vector2.Lerp(motion.WalkLift, motion.BoundLift, isMoving ? clock.Bound : 0f);
            float low = Ease(0f, 0.2f, seated);      // also while it gets up: only the last of the way is like any other step
            at.y += arc * ((isHand ? lift.x : Mathf.Lerp(lift.y, motion.SeatStep.y, low)) + 0.5f * Mathf.Max(0f, to.y - step.From.y));
            // right after a landing everything stays gathered: a foot still behind the body would fold up onto its back
            float stretching = Ease(0f, motion.GatherSeconds, groundedFor);
            float run = Mathf.Clamp01(strideSpeed.magnitude / ape.Tuning.RunSpeed);
            float trailing = isHand || !isMoving ? 0f : stretching * clock.Bound * run * 14.1f * Mathf.Pow(s, 1.5f) * Mathf.Pow(1f - s, 2.5f);       // eases in, 1 before the middle of the way
            at += new Vector3(0f, motion.BoundTrail.y, -motion.BoundTrail.x) * trailing;
            if (isHand && isMoving)
            {
                // it stretches out ahead and comes back to the ground, which is already moving under it
                var stretched = Vector2.Lerp(motion.WalkReach, motion.BoundReach * run, clock.Bound);
                at += new Vector3(0f, stretched.y, stretched.x) * (stretching * 6.75f * s2 * (1f - s));       // 1 at two thirds of the way
            }
            // the wrist drops as the hand leaves and comes up to land; the toes trail and come up
            float roll = isHand ? 58f * arc * (1f - s) - 26f * arc * s : 62f * arc * (1f - s) + 30f * trailing - 14f * arc * s;
            var turn = facing * Quaternion.Euler(roll, 0f, 0f) * Quaternion.Slerp(step.FromTurn, back * landTurn, s2 * (3f - 2f * s));
            var joint = transform.position + facing * at;
            // never quite straight in the air; close to the ground it has to be exact
            var root = Shaft(n).T.position;
            var way = joint - root;
            float far = way.magnitude, soft = motion.SwingSoftness * (1f - s2 * s2), free = Mathf.Min(1f, 4f * s * (1f - s) * 2f);
            float span = LimbIk.FoldedLength(LimbIk.SoftLength(far, BoneLength(n), soft), BoneLength(n) * free * (isHand ? motion.SwingFold.x : Mathf.Lerp(motion.SwingFold.y, motion.SeatStep.x, low)), 0.07f * free);
            if (isMoving && isBounding)
            {
                // where it lands close under the body, up on a kerb or a slope, elbow and knee start to fold in time
                var coming = groundSpeed + Vector3.up * (slope * groundSpeed.magnitude);
                float landing = (landJoint - root - coming * Mathf.Max(left, 0f)).magnitude;
                span = Mathf.Min(span, landing + FoldSpeed * Mathf.Max(left, 0f));
            }
            // from behind to far ahead it goes down round the shoulder or the hip, as fast as a limb can
            float turnRate = Mathf.Lerp(motion.LimbTurn.x, motion.LimbTurn.y, 2f * run);
            joint = root + Round(n, way, turnRate, dt, out step.Behind) * span;
            TurnHint(n, facing, joint, dt);
            Bend(n, model.InverseTransformPoint(joint), step.Hint, 1f, isHand ? motion.HandOverreach : 1f);
            turnNow[n] = SinceRest(n, turn);
            isAimed[n] = true;
        }

        /// <summary>
        /// Feet in the air, once everything is in place: the toes point down only as far as there is room under the ankle, and a foot
        /// is lifted where not even a flat one has room, as over the edge of a step. So the step itself can stay low.
        /// </summary>
        void KeepFeetOffGround(float dt)
        {
            bool isOn = isOnGround && !IsRolling && HasLimbEnds;       // also while it steps down from a kerb
            for (int i = 0; i < footRaise.Length; i++)
            {
                int n = Hands + i;
                if (!isOn || isExact[n] || !isAimed[n])
                {
                    footRaise[i] = footFlat[i] = 0f;
                    footWas[i] = Vector3.zero;
                    continue;
                }
                Vector3 joint = Lower(n).T.TransformPoint(jointRest[n]);
                Quaternion turn = model.rotation * turnNow[n] * spaceRest[n], before = turn;
                Vector3 going = footWas[i] == Vector3.zero ? Vector3.zero : Vector3.ProjectOnPlane(joint - footWas[i], Vector3.up) / Mathf.Max(dt, 0.001f);
                footWas[i] = joint;
                float speed = Vector3.Dot(going, Quaternion.Euler(0f, drawnFacing, 0f) * Vector3.forward);
                going = speed > 0f ? going + Vector3.up * (slope * speed) : Vector3.zero;       // on a slope the ground ahead is higher, and so is the foot by then; back it only jerks as it leaves the ground
                float soon = 0f;
                if (isMoving)
                {
                    // it begins to lift and to turn flat before it is over the edge
                    Vector3 there = joint + going * Mathf.Clamp(steps[n].Left, 0f, LookOver);
                    Quaternion flatter = turn;
                    soon = MissingUnder(ref there, ref flatter);
                    footFlat[i] = Mathf.MoveTowards(footFlat[i], Quaternion.Angle(turn, flatter), FlatRate * dt);
                    turn = Quaternion.RotateTowards(turn, flatter, footFlat[i]);
                }
                Vector3 free = joint;
                float now = MissingUnder(ref free, ref turn);
                footRaise[i] = Mathf.Max(now, Mathf.MoveTowards(footRaise[i], Mathf.Max(now, soon), (soon > footRaise[i] ? RaiseRate : LowerRate) * dt));
                if (footRaise[i] > 0f || free != joint)
                {
                    Bend(n, model.InverseTransformPoint(free + Vector3.up * footRaise[i]), steps[n].Hint, 1f, 1f);
                }
                if (turn != before)
                {
                    turnNow[n] = SinceRest(n, turn);
                }
            }
        }

        /// <summary>
        /// How much higher a foot has to be there, m. First it is turned as flat as it needs. That brings the toes further ahead, maybe
        /// over the next step, so it feels again. A heel that just touches the step behind it goes forward instead, not over the step.
        /// </summary>
        float MissingUnder(ref Vector3 joint, ref Quaternion turn)
        {
            const int Passes = 3;
            float deep = 0f;
            for (int pass = 0; pass < Passes; pass++)
            {
                if (!FeelSole(joint, turn, out var front, out var back, out var edge))
                {
                    return 0f;
                }
                Vector3 ahead = LimbIk.SideOf(turn * Vector3.forward, Vector3.up);
                float heel = Vector3.Dot(edge - joint - turn * SoleBack, ahead);
                if (edge.y > front.point.y + LeastEdge && heel < HeelTouch)
                {
                    joint += ahead * (heel + 0.002f);
                    back = front;
                    edge = front.point;
                }
                Vector3 up = GaitGround.Tread(front.normal);
                Quaternion flat = Quaternion.LookRotation(LimbIk.SideOf(turn * Vector3.forward, up), up);
                deep = Sunk(joint, turn, front, back, edge);
                if (deep <= 0f || pass == Passes - 1 || Sunk(joint, flat, front, back, edge) >= deep)
                {
                    break;
                }
                float least = 0f, most = 1f;
                for (int i = 0; i < 6; i++)
                {
                    float half = 0.5f * (least + most);
                    if (Sunk(joint, Quaternion.Slerp(turn, flat, half), front, back, edge) <= 0f)
                    {
                        most = half;
                    }
                    else
                    {
                        least = half;
                    }
                }
                turn = Quaternion.Slerp(turn, flat, most);
            }
            return Mathf.Max(0f, deep);
        }

        /// <summary>The ground under toes and heel, and the edge of a step between them. Without one, edge is the place under the heel.</summary>
        bool FeelSole(Vector3 joint, Quaternion turn, out RaycastHit front, out RaycastHit back, out Vector3 edge)
        {
            float reach = motion.ProbeUp + motion.ProbeDown;
            Vector3 rise = Vector3.up * motion.ProbeUp, ahead = LimbIk.SideOf(turn * Vector3.forward, Vector3.up);
            float nose = Mathf.Max(0f, Vector3.Dot(turn * (ToeTop - SoleFront), ahead));      // pointing down, the top of the toes is what touches the next step first
            bool isFront = GaitGround.Below(joint + turn * SoleFront + ahead * nose + rise, reach, out front), isBack = GaitGround.Below(joint + turn * SoleBack + rise, reach, out back);
            front = isFront ? front : back;
            back = isBack ? back : front;
            edge = back.point;
            Vector3 apart = front.point - back.point;
            if (isFront && isBack && Mathf.Min(Mathf.Abs(Vector3.Dot(apart, back.normal)), Mathf.Abs(Vector3.Dot(apart, front.normal))) > LeastEdge)      // on a slope they are not level either
            {
                // from the lower side, just under the upper one
                float top = Mathf.Max(front.point.y, back.point.y);
                Vector3 from = apart.y > 0f ? back.point : front.point, way = Vector3.ProjectOnPlane(apart.y > 0f ? apart : -apart, Vector3.up);
                from.y = top - 0.5f * LeastEdge;
                edge = from + way.normalized * (way.magnitude - GaitGround.Missing(from, way.normalized, way.magnitude));
                edge.y = top;
            }
            return isFront || isBack;
        }

        /// <summary>How deep the sole is in the ground, m: toes over the one place, heel over the other, and an edge between them.</summary>
        static float Sunk(Vector3 joint, Quaternion turn, in RaycastHit front, in RaycastHit back, Vector3 edge)
        {
            // straight down from the edge to the sole, for a foot is lifted straight up; square to a steep sole it is much less
            Vector3 along = turn * Vector3.forward, up = turn * Vector3.up, ahead = LimbIk.SideOf(along, Vector3.up), seen = edge - joint;
            float place = (Vector3.Dot(seen, ahead) + SoleDown * Vector3.Dot(up, ahead)) / Mathf.Max(0.1f, Vector3.Dot(along, ahead));
            float deep = seen.y + SoleDown * up.y - Mathf.Clamp(place, SoleBack.z, SoleFront.z) * along.y;       // just past the toes: they are still over the upper side
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 wide = Vector3.right * (side * SoleSide);
                deep = Mathf.Max(deep, Vector3.Dot(front.point - joint - turn * (SoleFront + wide), front.normal));
                deep = Mathf.Max(deep, Vector3.Dot(back.point - joint - turn * (SoleBack + wide), back.normal));
            }
            return deep;
        }

        /// <summary>On a tread there has to be room for the toes before the next step up, and for the heel before the last one. A foot is turned out, so a corner of it reaches further.</summary>
        static Vector3 WithRoom(Vector3 ball, Vector3 ahead)
        {
            Vector3 low = ball + Vector3.up * TreadUp;
            float toes = GaitGround.Missing(low, ahead, SoleFront.z - Ball + 0.025f), heel = GaitGround.Missing(low, -ahead, Ball - SoleBack.z + 0.03f);
            return ball + ahead * (heel - toes);
        }

        // ------------------------------------------------------------------ where
        static float TurnOut(int n) => n < Hands ? -SideOf(n) * 12f : SideOf(n) * 12f;

        /// <summary>Where a hand or foot belongs while standing, or in the middle of its time on the ground. From the capsule, in the way it faces.</summary>
        Vector3 Usual(int n)
        {
            float side = SideOf(n), bound = isMoving ? clock.Bound : 0f, apart = isMoving ? 0f : 1f;
            if (n < Hands)
            {
                bool isAlone = IsHandBusy(1 - n) && upright < 0.5f;
                float wide = isAlone ? motion.CarryHandSide : Mathf.Lerp(motion.FourHandSide, motion.BoundSides.x, bound);
                float shoulders = (RestSpine + motion.FourSpineExtra) * Mathf.Sin(motion.FourPitch * Mathf.Deg2Rad) - motion.FourHipBack;
                return new Vector3(side * wide, 0f, shoulders + motion.FourHandAhead + motion.BoundHandAhead * bound - side * 0.04f * apart);
            }
            if (!isMoving && (seated > 0.5f || isActing && act == IdleAct.Sit))     // the feet step out before it sits down, and back once it is up
            {
                // standing its legs do not reach that far: it stretches them out when it sits, and draws them in before it gets up
                bool isStretched = isActing && seated > 0.95f && actAge < motion.SitDownSeconds + actSeconds - DrawLegsIn;
                return new Vector3(side * motion.SeatFeet.x, 0f, (isStretched ? motion.SeatFeet.y : Mathf.Min(motion.SeatFeet.y, FeetToSit)) - motion.FourHipBack);
            }
            return new Vector3(side * Mathf.Lerp(motion.FourFootSide, motion.BoundSides.y, bound), 0f, motion.FourFootAhead + motion.BoundFootAhead * bound - motion.FourHipBack + side * 0.05f * apart);
        }

        /// <summary>The body does not move at all while it is blocked or switched off, whatever the stick says.</summary>
        void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing)
        {
            if (isBlocked || !ape.enabled)
            {
                moved = velocity = Vector3.zero;
                facing = ape.Facing;
                return;
            }
            ape.Foresee(seconds, out moved, out velocity, out facing);
        }

        /// <summary>
        /// Where a limb should land in some seconds: where the body will be by then, half of the way ahead that the body goes on
        /// over it, and on the ground that is really there. False when there is none.
        /// </summary>
        bool Landing(int n, float seconds, float stanceSeconds, float travel, out ContactTarget target)
        {
            bool isHand = n < Hands;
            Foresee(seconds, out var here, out _, out float facing);
            Foresee(seconds + (isBraking ? 0.6f : stanceSeconds), out var there, out var speed, out _);
            // when it comes to a stop it is going to stay there, so the limb belongs under the place where it stops
            var over = there - here;
            var ahead = Vector3.ClampMagnitude(isBraking && speed.sqrMagnitude < 0.01f ? over : over * 0.5f, 0.5f * travel);
            if (isBraking && isHand)
            {
                ahead += groundSpeed.normalized * (motion.BrakeReach * brake);
            }
            var turn = Quaternion.Euler(0f, facing, 0f);
            var body = transform.position + here;
            var spot = body + turn * Usual(n);
            target = new ContactTarget
            {
                Normal = Vector3.up,
                Direction = turn * Quaternion.Euler(0f, TurnOut(n), 0f) * Vector3.forward,
                Use = isHand && Within(slapAt, Slap) ? HandUse.Palm : HandUse.Knuckles,
                MaxStretch = isHand ? motion.HandOverreach : 1f,
            };
            var knee = Vector3.up * 0.4f;
            for (int i = 0; i < 3; i++)
            {
                // at the edge of a roof there may be nothing that far ahead: try closer by
                var point = spot + ahead * (1f - 0.5f * i);
                float level = transform.position.y + slope * Vector3.Dot(point - transform.position, turn * Vector3.forward);
                point.y = level;
                point = GaitGround.InFrontOfWalls(transform.position + knee, point + knee, motion.WallGap);
                point.y = level;
                target.Point = point;
                if (GaitGround.Below(point + Vector3.up * motion.ProbeUp, motion.ProbeUp + motion.ProbeDown, out var hit))
                {
                    target.Point = hit.point;
                    target.Normal = GaitGround.Tread(hit.normal);
                    target.Support = GaitGround.SupportOf(hit);
                    if (!isHand)
                    {
                        target.Point = WithRoom(hit.point, target.Direction);
                    }
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ elbows and knees
        /// <summary>Elbows bend back and knees forward, square to the limb wherever it points, so they never flip over.</summary>
        void TurnHint(int n, Quaternion facing, Vector3 joint, float dt)
        {
            var step = steps[n];
            var along = (joint - Shaft(n).T.position).normalized;
            var right = facing * Vector3.right;
            var bend = n < Hands ? Vector3.Cross(right, along) : Vector3.Cross(along, right);
            bend += right * (SideOf(n) * (n < Hands ? 0.3f : motion.KneesOut));
            var wish = (Quaternion.Inverse(model.rotation) * bend).normalized;
            step.Hint = Vector3.Slerp(step.Hint, wish, 1f - Mathf.Exp(-HintRate * dt));
        }

        /// <summary>The way the elbow or knee sticks out right now, in the space of the model.</summary>
        Vector3 DrawnHint(int n)
        {
            Vector3 first = Shaft(n).T.position, middle = Lower(n).T.position, last = model.TransformPoint(jointNow[n]);
            var off = Vector3.ProjectOnPlane(middle - first, (last - first).normalized);
            return off.sqrMagnitude < 4e-4f ? UsualHint(n).normalized : (Quaternion.Inverse(model.rotation) * off).normalized;
        }
    }
}
