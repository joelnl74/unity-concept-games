using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// On walls and trunks, over a lip and over low obstacles. A hand and the foot of the other side hold on while the other two
    /// go on; what holds on stays in its place on the wall until it lets go. Follows the body and never moves it.
    /// </summary>
    public partial class OrangutanPose
    {
        const float FarthestFoot = 0.99f;       // times the length of the leg, before a foot has to let go
        const float RestPhase = 0.03f;          // of the stride, where it starts: the lower hand and the lower foot go first
        const float SwingLook = 0.11f, LateLook = 0.05f, RestLook = 0.3f;      // s, between looks for a place to hold on to
        const float LipDistance = 0.05f;        // m, a hand on an edge corrects more than this
        const float LipLeft = 0.7f;             // m from the lip, where a hand no longer belongs to it
        const float MinRate = 0.15f;            // strides per second under which it stands still

        readonly ClimbLimb[] holds = { new ClimbLimb(), new ClimbLimb(), new ClimbLimb(), new ClimbLimb() };
        WallProbe feeler;
        Vector3 wallOut = Vector3.back, wallOff;
        Quaternion wall = Quaternion.identity;      // forward is to the wall, up is up along it
        Quaternion wallOffTurn = Quaternion.identity;
        Vector2 climbSpeed;
        float climbPhase, bodyPhase, climbAmount, heldAmount, lookClimb, lookAcross;
        bool isClimbing, isOnWall, isVaultHandOn, isPole;
        Vector3 poleMiddle;
        Transform poleSpace;
        float poleRadius, poleAt = -1f;

        ClimbPoseConfig ClimbLook => ape.Tuning.ClimbPose;

        static bool IsOffGround(ApeState state) => state == ApeState.Climb || state == ApeState.Mantle || state == ApeState.Vault;

        /// <summary>Holding on to a wall with this hand or foot.</summary>
        public bool HoldsWall(Limb limb) => ape.State == ApeState.Climb && holds[(int)limb].IsHolding && contacts[(int)limb].IsPlanted;

        /// <summary>It pulls at what it carries, looks at it, and stays where it is.</summary>
        public void ReactTooHeavy()
        {
            squashVel -= 5f;
            dip = Mathf.Max(dip, 0.12f);
        }

        // ------------------------------------------------------------------ coming and going
        void EnterClimbing(ApeState from, ApeState to)
        {
            if (to == ApeState.Climb)
            {
                isOnWall = isPole = false;
                poleAt = -1f;
                climbPhase = RestPhase;
                bodyPhase = 0f;
                climbAmount = heldAmount = 0f;
                climbSpeed = Vector2.zero;
            }
            isVaultHandOn = false;
            isClimbing = true;      // the first frame of the new pose starts from what is drawn now
            wallOff = Vector3.zero;
            wallOffTurn = Quaternion.identity;
            isWallNew = true;
        }

        void LeaveClimbing()
        {
            isClimbing = false;
            shift = visual.localPosition - Vector3.up * Pivot - trail;
        }

        bool isWallNew;

        /// <summary>Puts the hips and the back in place, gliding in from the pose before.</summary>
        void PlaceBody(Vector3 hips, Quaternion turn, float dt)
        {
            Vector3 place = hips + turn * Vector3.up * (Pivot - HipAboveFeet) + trail * 0.5f;
            if (isWallNew)
            {
                isWallNew = false;
                wallOff = visual.position - place;
                wallOffTurn = visual.rotation * Quaternion.Inverse(turn);
            }
            float fade = Mathf.Exp(-3f * dt / ClimbLook.SettleSeconds);
            wallOff *= fade;
            wallOffTurn = Quaternion.Slerp(Quaternion.identity, wallOffTurn, fade);
            visual.SetPositionAndRotation(place + wallOff, wallOffTurn * turn);
            shift = Vector3.zero;
        }

        // ------------------------------------------------------------------ on a wall
        void PoseClimb(float k, float t, float dt)
        {
            if (!HasLimbEnds || !hasSpine)
            {
                PoseAir(Quaternion.Euler(0f, ape.Facing, 0f), Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward, smoothVel, k, t);
                return;
            }
            dt = Mathf.Min(dt, 0.05f);
            ClimbPoseConfig look = ClimbLook;
            // the back follows an overhang or a sill only so far
            Vector3 flat = Vector3.ProjectOnPlane(ape.WallNormal, Vector3.up), wanted = ape.WallNormal;
            if (flat.sqrMagnitude < 0.04f)
            {
                flat = Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.back;
            }
            wanted = (flat.normalized + Vector3.up * Mathf.Clamp(wanted.y * 0.6f, -0.45f, 0.35f)).normalized;
            if (!isOnWall)
            {
                isOnWall = true;
                wallOut = wanted;
                Arrive();
            }
            wallOut = Vector3.Slerp(wallOut, wanted, 1f - Mathf.Exp(-13f * dt)).normalized;
            wall = Quaternion.LookRotation(-wallOut, Vector3.up);
            Vector3 passing = ape.Velocity - ape.WallVelocity;
            var speed = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(passing, wall * Vector3.right), Vector3.Dot(passing, wall * Vector3.up)), 5f);
            climbSpeed = Vector2.Lerp(climbSpeed, speed, 1f - Mathf.Exp(-25f * dt));

            float rate = new Vector2(climbSpeed.x / look.StrideSide, climbSpeed.y / look.StrideUp).magnitude * (IsOneHanded ? 1.35f : 1f);
            bool isGoing = rate > MinRate;
            if (isGoing && climbAmount <= 0f && climbSpeed.x > Mathf.Abs(climbSpeed.y))
            {
                climbPhase = RestPhase + 0.5f;      // to the right the right hand goes first, or the body would pass under it
                bodyPhase = 0.5f;                   // the body itself does not jump to the other half of the stride
            }
            climbAmount = Mathf.MoveTowards(climbAmount, isGoing ? Mathf.Clamp01(rate / 1.2f) : 0f, dt / 0.15f);
            climbPhase = isGoing ? Mathf.Repeat(climbPhase + rate * dt, 1f) : climbAmount <= 0f ? RestPhase : climbPhase;
            heldAmount = Mathf.MoveTowards(heldAmount, ape.IsHeldBack ? 1f : 0f, dt / 0.12f);

            bodyPhase = Mathf.MoveTowards(bodyPhase, 0f, dt / 0.6f);
            PoseClimbBody(look, k, t, dt);
            for (int n = 0; n < Limbs; n++)
            {
                if (n < Hands && IsFull(n))
                {
                    contacts[n].Clear();
                    LiftOff(n, 0.1f);
                    continue;       // Carry moves it
                }
                DriveClimbLimb(n, isGoing ? rate : 0f, dt);
            }
        }

        bool IsOneHanded => ape.Carried != null;
        bool IsFull(int hand) => ape.Carried != null && hand == (ape.HandSide > 0 ? 0 : 1);

        void PoseClimbBody(ClimbPoseConfig look, float k, float t, float dt)
        {
            const float whole = Mathf.PI * 2f;
            float phase = climbPhase + bodyPhase, gap = ape.Tuning.Climb.BodyGap, beat = Mathf.Cos(whole * phase), up = Mathf.Clamp(climbSpeed.y, -1f, 1f);
            float steep = Mathf.Lerp(0.55f, 1f, climbAmount), idle = 1f - climbAmount;
            // the right shoulder is up when the right hand has just reached, and then the body swings under that hand
            float roll = look.Roll * beat * steep, yaw = -look.Yaw * beat * steep;
            float strain = heldAmount * Mathf.Abs(Mathf.Sin(t * 6.5f));
            float rise = look.Heave * climbAmount * Mathf.Cos(2f * whole * (phase - 0.14f)) + look.HeldBack.x * strain + 0.006f * idle * Mathf.Sin(t * 2.1f);
            float spine = RestSpine + look.SpineExtra;
            float lean = Mathf.Asin(Mathf.Clamp((look.BodyOut.x - look.BodyOut.y) / spine, -0.7f, 0.7f)) * Mathf.Rad2Deg;
            // going sideways the head stays a little behind, or it would lean into the arm that leads
            roll -= Mathf.Clamp(climbSpeed.x, -1.5f, 1.5f) * look.SideLean;
            var turn = wall * Quaternion.Euler(lean, yaw, roll);
            Vector3 hips = ape.Centre + wallOut * (look.BodyOut.x - gap) + wall * new Vector3(look.Sway * Mathf.Cos(whole * (phase - 0.13f)) * steep, look.HipUp + rise, 0f);
            PlaceBody(hips, turn, dt);
            var twist = Quaternion.Euler(0f, 0.5f * yaw, 0f);
            Spine(Quaternion.Euler(-0.5f * look.Bend, 0f, 0f) * Quaternion.Inverse(twist), Quaternion.Euler(0.5f * look.Bend, 0f, 0f) * twist, look.SpineExtra, 1f - Mathf.Exp(-22f * dt));

            // eyes on where it goes; holding still it looks where the player looks
            lookClimb = Mathf.Lerp(lookClimb, -8f - look.LookUp * (Mathf.Abs(climbSpeed.y) > 0.2f ? up : 0f) - 10f * heldAmount, k * 0.6f);
            Vector3 aim = Quaternion.Inverse(wall) * ape.AimForward;
            // the head is there before the body is
            lookAcross = Mathf.Lerp(lookAcross, Mathf.Abs(climbSpeed.x) > 0.2f ? Mathf.Clamp(climbSpeed.x, -1f, 1f) : 0f, k * 0.8f);
            float side = Mathf.Clamp(Mathf.Atan2(aim.x, Mathf.Max(aim.z, 0.2f)) * Mathf.Rad2Deg, -45f, 45f) * idle + look.LookSide * lookAcross;
            side += look.HeldBack.y * heldAmount * Mathf.Sin(t * 13f);
            SetQ(head, Quaternion.Inverse(model.rotation) * wall * Quaternion.Euler(lookClimb, side, 0f), k);
        }

        /// <summary>All four on their way to the wall: first the hands, then the feet.</summary>
        void Arrive()
        {
            ClimbPoseConfig look = ClimbLook;
            for (int n = 0; n < Limbs; n++)
            {
                bool isFirst = n < Hands ? n == (ape.HandSide > 0 ? 1 : 0) : n - Hands == (ape.HandSide > 0 ? 0 : 1);
                Vector2 when = n < Hands ? look.HandArrives : look.FootArrives;
                contacts[n].Clear();
                LiftOff(n, isFirst ? when.x : when.y);
            }
        }

        /// <summary>On its way from where it is drawn now.</summary>
        void LiftOff(int n, float seconds) => LiftOff(n, model.TransformPoint(jointNow[n]), model.rotation * turnNow[n] * spaceRest[n], seconds);

        void LiftOff(int n, Vector3 joint, Quaternion turn, float seconds) => holds[n].Go(joint - ape.Centre, turn, seconds);

        /// <summary>When in the stride a limb takes hold, and for which share of it it holds on.</summary>
        void ClimbTiming(int n, out float lands, out float stance)
        {
            stance = ClimbLook.Stance;
            if (IsOneHanded)
            {
                // the only hand goes quickly while both feet stand
                lands = n < Hands ? 0f : n == Hands ? 0.30f : 0.68f;
                stance = n < Hands ? 0.78f : 0.66f;
                return;
            }
            lands = n == (int)Limb.HandR || n == (int)Limb.FootL ? 0f : 0.5f;
        }

        void DriveClimbLimb(int n, float rate, float dt)
        {
            ClimbLimb limb = holds[n];
            limb.Age += dt;
            ClimbTiming(n, out float lands, out float stance);
            float since = Mathf.Repeat(climbPhase - lands, 1f);
            if (limb.IsHolding && !limb.HasPlace)
            {
                contacts[n].Clear();        // what it held on to is gone
                LiftOff(n, ClimbLook.RestStep);
            }
            else if (limb.IsHolding && (!contacts[n].IsPlanted || contacts[n].Planting != limb.Planting))
            {
                LiftOff(n, ClimbLook.RestStep);
            }
            if (limb.IsHolding)
            {
                if (!LetsGo(n, rate, since, stance, out float seconds))
                {
                    contacts[n].Hint = ClimbHint(n);
                    return;
                }
                contacts[n].Resolve(out var point, out var normal, out var direction);
                Reach(n, contacts[n].Use, 0f, point, normal, direction, out var joint, out var turn);
                contacts[n].Clear();
                LiftOff(n, joint, turn, seconds);
            }
            Swing(n, limb, rate, since, stance, dt);
        }

        bool LetsGo(int n, float rate, float since, float stance, out float seconds)
        {
            ClimbPoseConfig look = ClimbLook;
            ClimbLimb limb = holds[n];
            contacts[n].Resolve(out var point, out var normal, out var direction);
            float pull = Pull(n, contacts[n].Use, 0f, point, normal, direction), most = n < Hands ? look.HandStretch : FarthestFoot;
            seconds = look.RestStep;
            if (pull > most * 1.02f)
            {
                seconds = rate > 0f ? Mathf.Min((1f - since) / rate, look.RestStep) : look.RestStep;
                return true;
            }
            if (rate > 0f && n < Hands && holds[1 - n].IsHolding && limb.Age > 0.05f && IsPassingUnder(n, point))
            {
                seconds = Mathf.Min((1f - since) / rate, look.RestStep);
                return true;
            }
            if (rate > 0f)
            {
                seconds = (1f - since) / rate;
                return since >= stance && limb.Age > Mathf.Max(0.03f, 0.6f * stance / rate);        // not again when it was early
            }
            if (limb.Age < look.RestStep || !IsPartnerHolding(n) && !IsHangingByTheOther(n) || !limb.MayLook(RestLook))
            {
                return false;
            }
            // a hand that took the lower lip of an edge belongs on top of it
            return FindPlace(n, Vector2.zero, true, out WallHold rest, out _, out _) && (rest.Point - point).magnitude > (n < Hands && rest.IsEdge ? LipDistance : look.RestDistance);
        }

        /// <summary>Going along the wall the head is about to come under this hand, so its arm would go through it.</summary>
        bool IsPassingUnder(int hand, Vector3 point)
        {
            float side = SideOf(hand);
            return side * climbSpeed.x > 0.2f && side * Vector3.Dot(point - ape.Centre, wall * Vector3.right) < ClimbLook.HandInside;
        }

        /// <summary>The pair that has to stay on the wall while this one moves.</summary>
        bool IsPartnerHolding(int n)
        {
            int pair = n == 0 || n == 3 ? 1 : 0;        // left hand with right foot, and the other way round
            int hand = pair == 0 ? 0 : 1, foot = pair == 0 ? 3 : 2;
            return (holds[hand].IsHolding || IsFull(hand)) && holds[foot].IsHolding;
        }

        /// <summary>This is a hand, the other hand holds, and there is nothing for the feet.</summary>
        bool IsHangingByTheOther(int n) => n < Hands && holds[1 - n].IsHolding && !holds[(int)Limb.FootL].IsHolding && !holds[(int)Limb.FootR].IsHolding;

        /// <summary>One frame on the way to the next place.</summary>
        void Swing(int n, ClimbLimb limb, float rate, float since, float stance, float dt)
        {
            ClimbPoseConfig look = ClimbLook;
            bool isHand = n < Hands;
            limb.Left = Mathf.Min(limb.Left - dt, rate > 0f && since >= stance ? Mathf.Max((1f - since) / rate, 0f) : float.MaxValue);
            float left = Mathf.Max(limb.Left, 0f), stretch = isHand ? look.HandStretch : 1f;
            if (limb.MayLook(left > 0f ? SwingLook : LateLook))
            {
                Vector2 ahead = climbSpeed * (left + (rate > 0f ? 0.5f * stance / rate : 0f));
                if (FindPlace(n, ahead, rate <= 0f, out WallHold found, out Vector3 along, out HandUse use))
                {
                    limb.Aim(found, along, use);
                }
                else
                {
                    limb.NoPlace();
                }
            }
            if (!limb.HasPlace)
            {
                Dangle(n, limb, dt);
                return;
            }
            ContactTarget target = limb.Target(ClimbHint(n), stretch);
            float pull = Pull(n, target.Use, 0f, target.Point, target.Normal, target.Direction);
            if (limb.Left <= 0f && pull <= (isHand ? look.HandStretch : FarthestFoot))
            {
                Plant((Limb)n, target, 0f);
                limb.Hold(contacts[n].Planting);
                return;
            }
            limb.Progress += (1f - limb.Progress) * Mathf.Clamp01(dt / (left + dt));
            float s = limb.Progress, ease = s * s * (3f - 2f * s), arc = Mathf.Sin(Mathf.PI * s);
            Reach(n, target.Use, 0f, target.Point, target.Normal, target.Direction, out var landJoint, out var landTurn);
            Vector3 joint = Vector3.Lerp(ape.Centre + limb.From, landJoint, ease);
            joint += wallOut * (arc * (isHand ? look.Lift.x : look.Lift.y));
            if (isHand)
            {
                joint += wall * Vector3.right * (SideOf(n) * look.SideRound * Sideways * arc);       // round the head, not over it
            }
            // fingers and toes trail and then come up to the wall
            float roll = (isHand ? 34f : 26f) * arc * (1f - 1.4f * s);
            Quaternion turn = Quaternion.AngleAxis(roll, wall * Vector3.right) * Quaternion.Slerp(limb.FromTurn, landTurn, ease);
            Bend(n, model.InverseTransformPoint(joint), ClimbHint(n), 1f, stretch);
            turnNow[n] = SinceRest(n, turn);
            isAimed[n] = true;
            if (isHand)
            {
                isOpen[n] = target.Use == HandUse.Palm || s < 0.75f;
            }
        }

        /// <summary>Nothing to hold on to there: beside a post, or below the edge it hangs from.</summary>
        void Dangle(int n, ClimbLimb limb, float dt)
        {
            limb.Progress = Mathf.MoveTowards(limb.Progress, 1f, dt / 0.2f);
            float side = SideOf(n), s = limb.Progress;
            Vector3 rest = n < Hands ? new Vector3(side * 0.24f, 0.40f, 0.14f) : new Vector3(side * 0.13f, -0.44f, 0.10f);
            Vector3 joint = Vector3.Lerp(ape.Centre + limb.From, ape.Centre + wall * rest, s * s * (3f - 2f * s));
            Bend(n, model.InverseTransformPoint(joint), ClimbHint(n), 1f, 1f);
            Quaternion turn = n < Hands ? wall * Quaternion.LookRotation(Vector3.up, Vector3.back) : wall * Quaternion.LookRotation(Vector3.forward + Vector3.down * 0.8f, Vector3.up);
            turnNow[n] = SinceRest(n, Quaternion.Slerp(limb.FromTurn, turn, s));
            isAimed[n] = true;
        }

        /// <summary>0 climbing up or down, 1 going along the wall.</summary>
        float Sideways => Mathf.Clamp01(Mathf.Abs(climbSpeed.x) / 0.8f);

        /// <summary>Elbows and knees out to the side, where there is room.</summary>
        Vector3 ClimbHint(int n) => n < Hands ? new Vector3(SideOf(n) * (1f + ClimbLook.SideElbow * Sideways), -0.75f, -0.35f) : new Vector3(SideOf(n), 0.25f, 0.12f);

        /// <summary>Where a hand or foot finds hold when the body is ahead metres further: right and up over the wall.</summary>
        bool FindPlace(int n, Vector2 ahead, bool isResting, out WallHold hold, out Vector3 along, out HandUse use)
        {
            ClimbPoseConfig look = ClimbLook;
            bool isHand = n < Hands;
            float side = SideOf(n);
            Vector2 usual = isHand ? look.Hand : look.Foot;
            if (isHand)
            {
                usual.x += look.SideReach * Sideways;
            }
            usual.x *= side;
            if (isResting)
            {
                usual.y += (n == (int)Limb.HandR || n == (int)Limb.FootL ? 1f : -1f) * (isHand ? look.RestSplit.x : look.RestSplit.y);
            }
            if (isHand && IsOneHanded)
            {
                usual.x *= 0.35f;
            }
            feeler ??= new WallProbe(ape.Tuning.Climb);
            float gap = ape.Tuning.Climb.BodyGap;
            hold = default;
            use = HandUse.Palm;
            along = wall * Vector3.up;
            if (FindOnPole(n, new Vector3(ahead.x * 0.5f, ahead.y + usual.y, 0f), gap, out hold, out along, out use))
            {
                return true;
            }
            use = HandUse.Palm;
            along = wall * Vector3.up;
            bool isFound = false;
            for (int i = 0; i < 3 && !isFound; i++)
            {
                // closer to the middle when there is nothing: on a post, or at the end of a wall
                Vector3 from = ape.Centre + wall * new Vector3(ahead.x + usual.x * (1f - 0.5f * i), ahead.y + usual.y, 0f);
                // at a corner the edge runs away to both sides
                isFound = feeler.FindHold(from, wall * Vector3.forward, isHand && i > 0 ? gap + 0.2f : gap, isHand, Mathf.Max(usual.y + ahead.y - ape.Tuning.Climb.TopRoom, 0f) + 0.16f, out hold);
            }
            if (!isFound)
            {
                return false;
            }
            if (hold.IsEdge)
            {
                Vector3 into = Vector3.ProjectOnPlane(-wallOut, Vector3.up).normalized;
                if (hold.IsThin)
                {
                    use = HandUse.Grip;
                    along = Vector3.Cross(Vector3.up, into);
                    return true;
                }
                along = into + wall * Vector3.right * (side * (isHand ? -0.15f : 0.35f));
                if (!isHand)
                {
                    hold.Normal = (Vector3.up - into * 0.45f).normalized;       // on its toes
                }
                return true;
            }
            along = Vector3.ProjectOnPlane(wall * new Vector3(isHand ? -side * 0.3f : side * look.FootOut, 1f, 0f), hold.Normal);
            return true;
        }

        /// <summary>
        /// On a lamp post or a thin trunk the hands close round it one above the other, and the soles press against both sides.
        /// </summary>
        bool FindOnPole(int n, Vector3 place, float gap, out WallHold hold, out Vector3 along, out HandUse use)
        {
            hold = default;
            use = HandUse.Grip;
            along = Vector3.up;
            float thickest = ClimbLook.ThickestPole;
            if (n == 0 || isPole && (n >= Hands || poleSpace == null) || Time.time - poleAt > 0.25f)
            {
                // the left hand looks for all of them; a foot looks for itself, because the post can end
                isPole = feeler.FindPole(ape.Centre + wall * place, wall * Vector3.forward, gap, thickest, out poleMiddle, out poleRadius, out poleSpace);
                poleAt = Time.time;
            }
            else if (isPole)
            {
                poleMiddle.y = ape.Centre.y + place.y;
            }
            if (!isPole)
            {
                return false;
            }
            hold.Space = poleSpace;
            hold.Point = new Vector3(poleMiddle.x, ape.Centre.y + place.y, poleMiddle.z);
            Vector3 right = wall * Vector3.right, away = Vector3.ProjectOnPlane(wallOut, Vector3.up).normalized;
            if (n < Hands)
            {
                hold.Normal = away;
                return true;
            }
            float side = SideOf(n);
            hold.Normal = (right * side + away * 0.35f).normalized;
            hold.Point += hold.Normal * poleRadius;
            use = HandUse.Palm;
            along = (Vector3.up - away * 0.6f).normalized;
            return true;
        }

        // ------------------------------------------------------------------ over a lip
        void PoseMantle(Quaternion facing, float k, float dt)
        {
            if (!HasLimbEnds || !hasSpine)
            {
                PoseAir(facing, facing * Vector3.forward, smoothVel, k, Time.time);
                return;
            }
            ClimbPoseConfig look = ClimbLook;
            float share = ape.MoveShare;
            Vector3 lip = ape.LedgePoint, ahead = facing * Vector3.forward, right = facing * Vector3.right;
            // bent over the edge half way, then as it stands on all fours
            float pitch = share < 0.5f ? Mathf.Lerp(look.LipPitch.x, look.LipPitch.y, Ease(0f, 0.5f, share)) : Mathf.Lerp(look.LipPitch.y, look.LipPitch.z, Ease(0.5f, 1f, share));
            float back = Mathf.Lerp(look.BodyOut.x - ape.Tuning.Climb.BodyGap, motion.FourHipBack, Ease(0.1f, 0.6f, share)) + 0.10f * Mathf.Sin(Mathf.PI * share);
            float level = Mathf.Lerp(look.HipUp, motion.FourHipHeight - Pivot, Ease(0.2f, 1f, share));
            float first = ape.HandSide > 0 ? 1f : -1f, tilt = Mathf.Sin(Mathf.PI * share) * 7f * first;
            var turn = facing * Quaternion.Euler(pitch, 0f, tilt);
            PlaceBody(ape.Centre - ahead * back + Vector3.up * level, turn, dt);
            float bend = Mathf.Lerp(look.Bend, -2f * motion.FourBend, share);
            Spine(Quaternion.Euler(-0.5f * bend, 0f, 0f), Quaternion.Euler(0.5f * bend, 0f, 0f), Mathf.Lerp(look.SpineExtra, motion.FourSpineExtra, share), 1f - Mathf.Exp(-22f * dt));
            SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(Mathf.Lerp(-18f, 6f, share), 0f, 0f), k);

            for (int i = 0; i < Hands; i++)
            {
                if (IsFull(i))
                {
                    continue;
                }
                if (share < look.LipLetGo && !contacts[i].IsPlanted)
                {
                    Plant((Limb)i, new ContactTarget
                    {
                        Point = lip + right * (SideOf(i) * look.LipHandSide) + ahead * look.LipHandIn,
                        Normal = Vector3.up,
                        Direction = ahead - right * (SideOf(i) * 0.25f),
                        Hint = new Vector3(SideOf(i), 0.1f, -0.7f),
                        Use = HandUse.Palm,
                        MaxStretch = look.HandStretch,
                    }, 0.07f);
                }
                // also when the hands have to go on to the outer edge of what hangs over the lip
                else if (contacts[i].IsPlanted && (share >= look.LipLetGo || (Read((Limb)i).Target - lip).sqrMagnitude > LipLeft * LipLeft))
                {
                    Release((Limb)i, 0.06f);
                }
                if (!contacts[i].IsPlanted)
                {
                    AimHand(i, upperArm[i].T.position + ahead * 0.30f + Vector3.down * 0.52f + right * (SideOf(i) * 0.05f), Vector3.up, ahead, HandUse.Knuckles, k * 2f, new Vector3(SideOf(i) * 0.4f, 0.2f, -1f));
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float side = SideOf(Hands + i);
                Vector2 when = side == -first ? look.FirstFoot : look.SecondFoot;
                float there = Ease(when.x, when.y, share);
                Vector3 hip = thigh[i].T.position;
                // the other leg stays stretched out behind while the first knee comes up
                Vector3 hang = hip + right * (side * 0.07f) + Vector3.down * Mathf.Lerp(0.36f, 0.24f, Ease(0.1f, 0.5f, share)) + ahead * Mathf.Lerp(0.06f, -0.24f, Ease(0.1f, 0.5f, share));
                Vector3 spot = lip + right * (side * 0.17f) + ahead * (side == -first ? 0.30f : 0.12f);
                if (GaitGround.Below(spot + Vector3.up * 0.4f, 1.6f, out var hit))
                {
                    spot = hit.point;
                }
                spot = Vector3.Lerp(hang, spot, there) + (Vector3.up * 0.10f - ahead * 0.08f + right * (side * 0.08f)) * Mathf.Sin(Mathf.PI * there);
                float behind = Ease(0.1f, 0.4f, share) * (1f - there);
                Vector3 sole = Vector3.Slerp(-ahead, Vector3.up, 0.25f + 0.75f * there), toes = Vector3.Slerp(Vector3.Slerp(Vector3.up, ahead + Vector3.down * 1.5f, 0.25f + 0.75f * behind), ahead, there);
                AimFoot(i, spot, sole, toes + right * (side * 0.25f), 0f, Mathf.Max(k, there), new Vector3(side * 0.9f, 0.2f, 0.7f));
            }
        }

        // ------------------------------------------------------------------ over an obstacle
        void PoseVault(Quaternion facing, float k, float dt)
        {
            if (!HasLimbEnds || !hasSpine)
            {
                PoseAir(facing, facing * Vector3.forward, smoothVel, k, Time.time);
                return;
            }
            ClimbPoseConfig look = ClimbLook;
            float share = ape.MoveShare, over = Mathf.Sin(Mathf.PI * Mathf.Clamp01(share));
            Vector3 ahead = facing * Vector3.forward, right = facing * Vector3.right;
            int h = ape.HandSide > 0 ? 1 : 0, o = 1 - h;
            float side = SideOf(h);
            float pitch = share < 0.6f ? Mathf.Lerp(look.VaultPitch.x, look.VaultPitch.y, share / 0.6f) : Mathf.Lerp(look.VaultPitch.y, look.VaultPitch.z, (share - 0.6f) / 0.4f);
            var turn = facing * Quaternion.Euler(0f, side * look.VaultYaw * over, -side * look.VaultRoll * over) * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 hips = ape.Centre - ahead * (0.18f + 0.06f * over) + Vector3.up * Mathf.Lerp(motion.FourHipHeight - Pivot, 0.02f, over) - right * (side * 0.10f * over);
            PlaceBody(hips, turn, dt);
            Spine(Quaternion.Euler(-8f * over, 0f, 0f), Quaternion.Euler(10f * over, 0f, 0f), 0.12f, 1f - Mathf.Exp(-22f * dt));
            SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(4f, 0f, 0f), k);

            // one hand carries it over, and stays where it was put until the body is well past
            Vector3 hand = ape.LedgePoint;
            float left = Vector3.Dot(hand - ape.Centre, ahead);
            bool isReached = left < look.VaultHand.x && left > look.VaultHand.y && (hand - upperArm[h].T.position).magnitude < BoneLength(h) * look.HandStretch + PalmOut;
            if (isReached && !isVaultHandOn)
            {
                isVaultHandOn = true;
                Plant((Limb)h, new ContactTarget { Point = hand, Normal = Vector3.up, Direction = ahead + right * (side * 0.35f), Hint = new Vector3(side, 0.2f, -0.6f), Use = HandUse.Palm, MaxStretch = look.HandStretch }, 0.04f);
            }
            else if (isVaultHandOn && left <= look.VaultHand.y && contacts[h].IsPlanted)
            {
                Release((Limb)h, 0.10f);
            }
            if (!contacts[h].IsPlanted)
            {
                if (left > 0f)
                {
                    AimHand(h, hand + Vector3.up * 0.05f, Vector3.up, ahead, HandUse.Palm, k * 2.2f, new Vector3(side, 0.2f, -0.6f));
                }
                else
                {
                    ArmTo(h, OnShoulder(h, new Vector3(0.12f, -0.42f, 0.36f)), k * 1.5f, new Vector3(side, 0.2f, -0.6f));
                }
            }
            if (!IsFull(o))
            {
                Vector3 balance = Vector3.Lerp(new Vector3(0.42f, 0.02f, -0.30f), new Vector3(0.08f, -0.46f, 0.36f), Ease(0.6f, 1f, share));
                ArmTo(o, OnShoulder(o, balance), k * 1.4f, new Vector3(-side, 0.4f, -0.4f));
                isOpen[o] = true;
            }
            for (int i = 0; i < 2; i++)
            {
                float s = SideOf(Hands + i);
                Vector3 tuck = look.VaultTuck, hip = thigh[i].T.position;
                // drawn up over the obstacle, the leg on the side of the hand a little later, and forward to land
                float drawn = Ease(0.05f, 0.4f, share - (i == h ? 0.08f : 0f)), out1 = Ease(0.70f, 0.94f, share);
                Vector3 trailing = hip + Vector3.down * 0.20f - ahead * 0.26f;
                // both legs swing past on the side without the hand
                Vector3 tucked = hip + right * (s * tuck.x * 0.4f - side * tuck.x) + Vector3.up * tuck.y + ahead * tuck.z;
                Vector3 spot = Vector3.Lerp(Vector3.Lerp(trailing, tucked, drawn), hip + Vector3.down * 0.26f + ahead * 0.27f, out1);        // ahead, so the heels are past the edge
                spot.y = Mathf.Max(spot.y, HighestUnder(spot, ahead) + 0.02f);
                AimFoot(i, spot, Vector3.Slerp(Vector3.up, -ahead + Vector3.up * 0.3f, 0.5f * (1f - drawn)), ahead + Vector3.down * (0.5f * drawn * (1f - out1)), 0f, k * 2f, new Vector3(s * 0.7f, 0.1f, 1f));
            }
        }

        /// <summary>The top of whatever is under a foot with its ball here, from the heel to the toes.</summary>
        static float HighestUnder(Vector3 ball, Vector3 ahead)
        {
            const float up = 0.45f, heel = -0.19f, toes = 0.08f;
            float top = float.MinValue;
            for (int i = 0; i < 3; i++)
            {
                if (GaitGround.Below(ball + ahead * Mathf.Lerp(heel, toes, i * 0.5f) + Vector3.up * up, up + 0.5f, out var hit))
                {
                    top = Mathf.Max(top, hit.point.y);
                }
            }
            return top;
        }

        // ------------------------------------------------------------------ the head beside the arms
        const float SkullUnderSocket = 0.055f;                          // m
        static readonly Vector3 Muzzle = new Vector3(0f, -0.09f, 0.14f);        // from the socket
        const int TurnTries = 8;
        Vector3 headAway, headPlace;                                    // the first one seen from the wall
        float turnedBack;                                               // degrees the head looks less far aside than it wants to
        bool hasHeadPlace;

        /// <summary>
        /// On a wall and on a hold the arms go up beside the head. Where one would go through it, the head leans and moves out of its way.
        /// After the arms are in place, because those cannot give: their hands hold on.
        /// </summary>
        void KeepHeadClear(float dt)
        {
            bool isWall = ape.State == ApeState.Climb && isOnWall, isOn = (isWall || ape.State == ApeState.Swing || ape.State == ApeState.Reach && !ape.ReachingCart) && HasLimbEnds && hasSpine;
            Quaternion ahead = isWall ? wall : Quaternion.Euler(0f, drawnFacing, 0f);
            int drinks = DrinkInHand == null ? -1 : inHand != null || ape.HandSide <= 0 ? 1 : 0;        // the hand with a can comes to the mouth
            if (!isOn && headAway.sqrMagnitude < 1e-7f && Mathf.Abs(turnedBack) < 0.1f)
            {
                return;
            }
            if (!hasHeadPlace)
            {
                hasHeadPlace = true;
                headPlace = head.T.localPosition;
            }
            head.T.localPosition = headPlace;
            ClimbPoseConfig look = ClimbLook;
            Vector3 neck = head.T.position, away = Vector3.zero;
            turnedBack = Mathf.Lerp(turnedBack, isWall ? TurnBack(neck, look) : 0f, 1f - Mathf.Exp(-30f * dt));
            head.T.rotation = Quaternion.AngleAxis(turnedBack, ahead * Vector3.up) * head.T.rotation;
            Vector3 skull = headSocket.position - headSocket.up * SkullUnderSocket, face = headSocket.position + headSocket.rotation * Muzzle;
            if (isOn)
            {
                for (int pass = 0; pass < 4; pass++)
                {
                    for (int n = 0; n < Hands; n++)
                    {
                        if (!isWall && n == drinks)
                        {
                            continue;
                        }
                        Vector3 shoulder = upperArm[n].T.position, elbow = foreArm[n].T.position, wrist = foreArm[n].T.TransformPoint(jointRest[n]);
                        away += OutOfTheWay(skull + away, shoulder, elbow, look.HeadRoom.x) + OutOfTheWay(skull + away, elbow, wrist, look.HeadRoom.x);
                        away += OutOfTheWay(face + away, shoulder, elbow, look.HeadRoom.y) + OutOfTheWay(face + away, elbow, wrist, look.HeadRoom.y);
                    }
                    away -= isWall ? wallOut * Mathf.Min(0f, Vector3.Dot(away, wallOut)) : Vector3.zero;        // never into the wall
                }
                away = Quaternion.Inverse(ahead) * away;
            }
            headAway = Vector3.Lerp(headAway, away, 1f - Mathf.Exp((isWall ? -24f : -9f) * dt));
            Vector3 up = skull - neck, place = up + ahead * headAway;
            Quaternion lean = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(up, place), look.HeadLean);
            head.T.SetPositionAndRotation(neck + Vector3.ClampMagnitude(place - lean * up, look.HeadSlide), lean * head.T.rotation);
        }

        /// <summary>It looks aside before the body goes there, and then an arm can still be in front of its face: only as far as there is room.</summary>
        float TurnBack(Vector3 neck, ClimbPoseConfig look)
        {
            Vector3 face = headSocket.position + headSocket.rotation * Muzzle - neck, ahead = Quaternion.Inverse(wall) * headSocket.forward;
            float aside = Mathf.Atan2(ahead.x, Mathf.Max(ahead.z, 0.01f)) * Mathf.Rad2Deg, best = 0f, least = float.MaxValue;
            for (int i = 0; i <= TurnTries; i++)
            {
                float back = -aside * i / TurnTries, missing = 0f;
                Vector3 place = neck + Quaternion.AngleAxis(back, wall * Vector3.up) * face;
                for (int n = 0; n < Hands; n++)
                {
                    Vector3 elbow = foreArm[n].T.position;
                    missing += OutOfTheWay(place, upperArm[n].T.position, elbow, look.HeadRoom.y).magnitude + OutOfTheWay(place, elbow, foreArm[n].T.TransformPoint(jointRest[n]), look.HeadRoom.y).magnitude;
                }
                if (missing < least - 0.002f)
                {
                    least = missing;
                    best = back;
                }
            }
            return best;
        }

        /// <summary>Half of the way that a point is short of its room from one half of an arm.</summary>
        static Vector3 OutOfTheWay(Vector3 point, Vector3 from, Vector3 to, float room)
        {
            Vector3 along = to - from, off = point - from - along * Mathf.Clamp01(Vector3.Dot(point - from, along) / Mathf.Max(along.sqrMagnitude, 1e-6f));
            float distance = off.magnitude;
            return distance >= room || distance < 1e-4f ? Vector3.zero : off * (0.5f * (room - distance) / distance);
        }

        /// <summary>What it carries, out of the way of the wall.</summary>
        Vector3 CarryOnWall(int hand)
        {
            Vector3 place = ClimbLook.CarryPlace;
            return Local(SideOf(hand) * place.x, place.y, place.z);
        }
    }
}
