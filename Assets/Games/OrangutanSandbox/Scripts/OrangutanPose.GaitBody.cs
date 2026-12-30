using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The torso, the head and the free hands on the ground: the back through walk and bound, the rise on two feet to scratch
    /// the head, and leaning into turns and out of a stop. OrangutanPose.Gait.cs moves the limbs under it.
    /// </summary>
    public partial class OrangutanPose
    {
        const float SinkSpeed = 1.3f;           // m/s, no faster into the arms than this
        const float SteepestSlope = 0.75f;      // rise per metre the body follows
        const float MostLevel = 0.35f;          // m, ground further up or down than this is not what it stands on

        bool isBodyNew = true, isRising, isScratching, isQuick;
        float restedFor, restUntil, upright, boundBody, walkAmount, slope, sideLean, dip, sunk, hipLevel, levelFrom, crowded;
        Vector3 bodyOff, lookNow;
        Quaternion bodyOffTurn = Quaternion.identity;

        /// <summary>Up on two feet with a hand at its head.</summary>
        public bool IsScratching => isScratching;
        /// <summary>0 on all fours, 1 on two feet.</summary>
        public float Upright => upright;
        /// <summary>The next rise to scratch its head comes now. For pictures and tests; any input still ends it.</summary>
        public void ScratchNow() => restUntil = restedFor;

        // ------------------------------------------------------------------ resting
        void Rest(bool isFirst)
        {
            restedFor = 0f;
            restUntil = isFirst ? motion.RestSeconds.x : motion.RestSeconds.y;
            isRising = isScratching = false;
        }

        void UpdateRest(float dt)
        {
            bool isResting = !isMoving && !hasStick && ape.Carried == null && ape.enabled && ape.State == ApeState.Ground;
            if (!isResting)
            {
                isQuick |= upright > 0f;
                Rest(isFirst: true);
            }
            else
            {
                restedFor += dt;
                float up = restedFor - restUntil;
                isRising = up > 0f && up < motion.RiseSeconds + motion.ScratchSeconds;
                isScratching = isRising && up > 0.4f * motion.RiseSeconds;
                if (up > 2f * motion.RiseSeconds + motion.ScratchSeconds)
                {
                    Rest(isFirst: false);
                }
            }
            bool isUp = isRising || ape.CarriesHeavy;
            isQuick &= upright > 0f && !isUp;
            upright = Mathf.MoveTowards(upright, isUp ? 1f : 0f, dt / (isQuick ? motion.DropSeconds : motion.RiseSeconds));
        }

        /// <summary>Not for walking on: it carries or throws something, or the orangutan is up on two feet.</summary>
        bool IsHandBusy(int hand) => isRising || ape.CarriesHeavy || hand == 1 && (ape.Carried != null || Time.time - throwAt < ThrowTime);

        void PoseFreeHand(int hand, float k, float t)
        {
            if (ape.CarriesHeavy || hand == 1 && !isRising)
            {
                return;     // Carry moves it
            }
            if (hand == 1 && isScratching)
            {
                ArmTo(1, head.T.position + model.rotation * new Vector3(0.13f, 0.17f + Mathf.Sin(t * 22f) * 0.025f, -0.02f), k * 0.8f, new Vector3(1f, -0.2f, 0.1f));
                return;
            }
            float side = SideOf(hand);
            ArmTo(hand, Local(side * 0.35f, 0.19f, 0.09f), k * 0.7f, new Vector3(side * 0.6f, -0.1f, -0.9f));
        }

        // ------------------------------------------------------------------ the back
        BodyKey OnFour => new BodyKey { HipHeight = motion.FourHipHeight, HipBack = motion.FourHipBack, Pitch = motion.FourPitch, Bend = -2f * motion.FourBend, Extra = motion.FourSpineExtra };
        BodyKey OnTwo => new BodyKey { HipHeight = motion.UprightHipHeight, HipBack = motion.UprightHipBack, Pitch = motion.UprightPitch, Bend = 0f, Extra = 0.02f };

        void PoseGaitBody(Quaternion facing, float k, float t, float dt)
        {
            const float whole = Mathf.PI * 2f;
            float run = Mathf.Clamp01(groundSpeed.magnitude / ape.Tuning.RunSpeed), phase = clock.Phase;
            boundBody = Mathf.MoveTowards(boundBody, isMoving && isBounding && !isBraking ? 1f : 0f, dt / motion.GaitChangeSeconds);
            walkAmount = Mathf.MoveTowards(walkAmount, isMoving ? 1f - brake : 0f, dt / motion.GaitChangeSeconds);
            float bounding = Mathf.SmoothStep(0f, 1f, boundBody), walking = walkAmount * (1f - bounding), up = Mathf.SmoothStep(0f, 1f, upright);

            var body = OnFour;
            if (boundBody > 0f)
            {
                float much = Mathf.Lerp(motion.BoundLeast, 1f, run);
                body = BodyKey.Lerp(body, BodyKey.Lerp(body, BodyKey.Loop(motion.BoundBody, phase), much), bounding);
            }
            body.HipBack += motion.BrakeBody.x * brake;
            body.HipHeight -= motion.BrakeBody.y * brake;
            body.Pitch += motion.BrakeBody.z * brake;
            if (up > 0f)
            {
                body = BodyKey.Lerp(body, OnTwo, up);
                body.Pitch += 12f * run * up;
            }
            float breath = Mathf.Sin(t * 1.9f) * (1f - run);
            body.HipHeight += motion.WalkBob * walking * Mathf.Cos(2f * whole * (phase + 0.05f)) + motion.BreathHeight * breath;
            body.Bend += 1.5f * breath;
            float sway = -motion.WalkSway * walking * Mathf.Sin(whole * phase);
            float yaw = -motion.WalkYaw * walking * Mathf.Sin(whole * (phase + 0.1f));
            // waiting: the weight goes from one arm to the other, the shoulders and the head come after it
            float waiting = Mathf.Max(0f, 1f - walkAmount - bounding - brake), beat = whole * t / motion.IdleSeconds;
            sway += motion.IdleSway * waiting * Mathf.Sin(beat);
            yaw += motion.IdleTurn.x * waiting * Mathf.Sin(beat - 0.7f);

            // sideways: into the turn, and over the only hand that walks
            float pull = Mathf.Clamp(yawRate * Mathf.Deg2Rad * groundSpeed.magnitude * motion.TurnLeanRate, -motion.TurnLean, motion.TurnLean);
            float alone = ape.Carried != null && !ape.CarriesHeavy ? motion.CarryLean : 0f;
            sideLean = Mathf.Lerp(sideLean, alone - pull, 1f - Mathf.Exp(-12f * dt));

            // the hard landing slaps the ground, every landing sinks in a little
            float slap = Within(slapAt, Slap) ? Mathf.Sin(Mathf.PI * (Time.time - slapAt) / Slap) * 0.12f : 0f;
            dip *= Mathf.Exp(-2.3f * dt / Mathf.Max(motion.LandDipSeconds, 0.01f));
            sunk = Mathf.MoveTowards(sunk, dip, SinkSpeed * dt);
            body.HipHeight = Mathf.Max(0.22f, body.HipHeight - slap - sunk);

            // right in front of a wall it draws back and rises, or its head would be in the wall
            float missing = GaitGround.Missing(transform.position + Vector3.up * 0.75f, facing * Vector3.forward, motion.HeadRoom);
            crowded = Mathf.Lerp(crowded, missing, isBodyNew ? 1f : 1f - Mathf.Exp(-16f * dt));
            body.HipBack += 0.5f * crowded;
            body.Pitch -= motion.HeadRoomRise * crowded;

            FindLevel(facing, dt);
            var before = visual.position;
            var beforeTurn = visual.rotation;
            float uphill = Mathf.Atan(slope) * Mathf.Rad2Deg * (1f - up);
            var turn = facing * Quaternion.AngleAxis(sideLean, Vector3.forward) * Quaternion.Euler(body.Pitch - uphill, yaw, 0f);
            var hips = transform.position + facing * new Vector3(sway - 0.004f * sideLean, 0f, -body.HipBack) + Vector3.up * (hipLevel + body.HipHeight + Mathf.Max(0f, -slope) * motion.DownhillRise);
            var place = hips + turn * Vector3.up * (Pivot - HipAboveFeet) + trail;
            if (isBodyNew)
            {
                isBodyNew = false;
                bodyOff = before - place;
                bodyOffTurn = beforeTurn * Quaternion.Inverse(turn);
            }
            float fade = Mathf.Exp(-3f * dt / motion.LandBlendSeconds);
            bodyOff *= fade;
            bodyOffTurn = Quaternion.Slerp(Quaternion.identity, bodyOffTurn, fade);
            visual.SetPositionAndRotation(place + bodyOff, bodyOffTurn * turn);
            shift = Vector3.zero;

            var twist = Quaternion.Euler(0f, -0.6f * yaw, 0f);
            Spine(Quaternion.Euler(-0.5f * body.Bend, 0f, 0f) * twist, Quaternion.Euler(0.5f * body.Bend, 0f, 0f) * Quaternion.Inverse(twist), body.Extra, SettleRate(dt));

            // the head stays level and looks ahead, whatever the back does under it
            var look = LookAt(run) + new Vector3(4f + 0.12f * (body.Pitch - motion.FourPitch) * bounding + breath, 0f, -motion.IdleTurn.y * waiting * Mathf.Sin(beat - 1.3f));
            lookNow = Vector3.Lerp(lookNow, look, k);
            SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(lookNow), Mathf.Max(k, 1f - bodyOff.magnitude * 4f));
        }

        /// <summary>The back follows its keys exactly, except for a moment after coming from another state.</summary>
        float SettleRate(float dt) => bodyOff.sqrMagnitude > 4e-4f ? 1f - Mathf.Exp(-30f * dt) : 1f;

        /// <summary>Height of the ground under the hips and the way it goes up ahead, seen from the feet of the capsule.</summary>
        void FindLevel(Quaternion facing, float dt)
        {
            const float back = 0.2f, ahead = 0.25f;
            // a little ahead, which makes up for the smoothing: the hips are up when the feet are
            var here = transform.position + groundSpeed * motion.GroundSmoothSeconds;
            float hips = LevelAt(here - facing * Vector3.forward * back), hands = LevelAt(here + facing * Vector3.forward * ahead);
            float steep = Mathf.Clamp((hands - hips) / (back + ahead), -SteepestSlope, SteepestSlope);
            float follow = isBodyNew ? 1f : 1f - Mathf.Exp(-dt / motion.GroundSmoothSeconds);
            // smooth in the world: over a kerb the capsule pops up and drops, the hips only follow the ground
            float popped = isBodyNew || Mathf.Abs(hips) >= MostLevel ? 0f : transform.position.y - levelFrom;
            levelFrom = transform.position.y;
            hipLevel = Mathf.Lerp(Mathf.Clamp(hipLevel - popped, -MostLevel, MostLevel), hips, follow);
            slope = Mathf.Lerp(slope, steep, follow);
        }

        float LevelAt(Vector3 place)
        {
            return GaitGround.Below(place + Vector3.up * motion.ProbeUp, motion.ProbeUp + motion.ProbeDown, out var hit) ? Mathf.Clamp(hit.point.y - transform.position.y, -MostLevel, MostLevel) : 0f;
        }
    }
}
