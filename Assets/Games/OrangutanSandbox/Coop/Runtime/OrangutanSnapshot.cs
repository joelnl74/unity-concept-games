using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Everything the pose needs to draw an orangutan somewhere else: 18 bytes, 8 more while it holds or reaches for something,
    /// 8 more while it swings and points at the next hold, 2 more on a wall, 8 more when that moves, and 6 more on the way over an edge.
    /// What it does by itself while it stands costs nothing: that is in bits which only climbing needs. Holds are numbers in the list of the level, which is the same in
    /// both windows because the session only accepts the same version.
    /// </summary>
    public struct OrangutanSnapshot : INetworkSerializable, ITimedMotion
    {
        private const ushort NoGrip = ushort.MaxValue;
        private const int FacingBits = 11, FacingShift = 21, ShareBits = 7, ShareShift = 13;
        private const float LocalStep = 0.002f;     // m on the hold itself; bars are shorter than 65 m

        private ushort clock;
        private ushort x, y, z;
        private uint speed;         // 30 bits, and 2 for the way it hangs
        private uint bits;          // 0-3 state, 4 right hand, 5.. flags, 13-19 share of the way over an edge, 20 held back, 21.. facing. On the ground 13-16 what it does by itself, 17 with the right arm, 18-20 for how long
        private byte lookYaw, lookPitch;
        private ushort hold, target;
        private short holdX, holdY, holdZ;
        private ushort targetX, targetY, targetZ;
        private ushort wall;        // its normal: 9 bits round, 7 bits up and down
        private uint mover;         // what it is on when that moves; then the place is on that
        private short onX, onY, onZ;
        private ushort ledgeX, ledgeY, ledgeZ;

        private const uint StateMask = 15u, RightHand = 1u << 4, Blow = 1u << 5, Hard = 1u << 6, ToCart = 1u << 7, IntoCart = 1u << 8, HasHold = 1u << 9, HasTarget = 1u << 10,
            HasWall = 1u << 11, HasLedge = 1u << 12, OnMover = 1u << 13, HeldBack = 1u << 20;     // on a wall there is no share, so its first bit is free
        private const int ActShift = 13, ActAgeShift = 18;
        private const uint ActMask = 15u, ActRight = 1u << 17, ActAgeMask = 7u;
        /// <summary>s; the age of an act is told in steps this long, and the last step has no end. Enough for all of the longest one, sitting.</summary>
        public const float ActAgeStep = 1.5f;
        private const int WallTurnBits = 9, WallTiltBits = 7;

        public ushort Clock => clock;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public ApeState State => (ApeState)(bits & StateMask);
        public int HandSide => Is(RightHand) ? 1 : -1;
        /// <summary>It uses what it carries: a leaf blower blows, a camera is held up.</summary>
        public bool UsesTool => Is(Blow);
        public bool LandedHard => Is(Hard);
        public bool CartTargeted => Is(ToCart);
        public bool ReachingCart => Is(IntoCart) && State == ApeState.Reach;
        /// <summary>The same bit while it is not reaching for anything.</summary>
        public bool IsSelfie => Is(IntoCart) && State != ApeState.Reach;
        public float Facing => Quantize.Turn(bits >> FacingShift, FacingBits);
        public int GrabStyle => (int)(speed >> 30);
        public float LookYaw => Quantize.Turn(lookYaw, 8);
        public float LookPitch => (sbyte)lookPitch;
        public int HoldIndex => Is(HasHold) ? hold : -1;
        public Vector3 HoldLocal => new Vector3(holdX, holdY, holdZ) * LocalStep;
        public int TargetIndex => Is(HasTarget) ? target : -1;
        public Vector3 TargetPoint => Quantize.Place(targetX, targetY, targetZ);

        /// <summary>Away from the wall it climbs. The wall itself is felt with casts, in every window for itself.</summary>
        public Vector3 WallNormal => Is(HasWall) ? Quaternion.Euler(90f - 180f * (wall >> WallTurnBits) / ((1 << WallTiltBits) - 1), Quantize.Turn(wall & ((1u << WallTurnBits) - 1u), WallTurnBits), 0f) * Vector3.forward : Vector3.up;
        public uint Mover => Is(HasWall) && Is(OnMover) ? mover : 0u;
        /// <summary>Its feet, in the space of the mover.</summary>
        public Vector3 OnMoverAt => new Vector3(onX, onY, onZ) * LocalStep;
        public bool IsHeldBack => Is(HasWall) && Is(HeldBack);
        public bool HasLedgePoint => Is(HasLedge);
        public Vector3 LedgePoint => Quantize.Place(ledgeX, ledgeY, ledgeZ);
        public float MoveShare => !Is(HasLedge) ? 0f : ((bits >> ShareShift) & ((1u << ShareBits) - 1u)) / (float)((1 << ShareBits) - 1);

        /// <summary>What it does by itself while it stands still.</summary>
        public IdleAct Act => State == ApeState.Ground ? (IdleAct)(bits >> ActShift & ActMask) : IdleAct.None;
        /// <summary>With which arm: 0 left, 1 right.</summary>
        public int ActHand => Is(ActRight) ? 1 : 0;
        /// <summary>s; it goes on for at least this long already, see ActAgeStep.</summary>
        public float ActAge => (bits >> ActAgeShift & ActAgeMask) * ActAgeStep;
        public bool IsActAgeOpen => (bits >> ActAgeShift & ActAgeMask) == ActAgeMask;

        private bool Is(uint flag) => (bits & flag) != 0;

        /// <summary>A state this build knows. Places and speeds cannot be out of range.</summary>
        public bool IsValid(int grips) => (bits & StateMask) <= (uint)ApeState.Vault && Act <= IdleAct.Drink && HoldIndex < grips && TargetIndex < grips;

        public static OrangutanSnapshot Take(OrangutanController ape, OrangutanPose pose, SandboxLevel level, ushort clock)
        {
            var s = new OrangutanSnapshot { clock = clock };
            Quantize.Place(ape.transform.position, out s.x, out s.y, out s.z);
            var look = Quaternion.LookRotation(ape.AimForward).eulerAngles;
            s.speed = Quantize.Speed(ape.Velocity) | (uint)(pose.GrabStyle & 3) << 30;
            s.bits = (uint)ape.State | Quantize.Turn(ape.Facing, FacingBits) << FacingShift;
            s.lookYaw = (byte)Quantize.Turn(look.y, 8);
            s.lookPitch = (byte)(sbyte)Mathf.Clamp(Mathf.RoundToInt(Mathf.DeltaAngle(0f, look.x)), -90, 90);
            s.Set(RightHand, ape.HandSide > 0);
            s.Set(Blow, ape.Blowing || ape.IsPhotographing);
            s.Set(Hard, ape.LandedHard);
            s.Set(ToCart, ape.CartTargeted);
            s.Set(IntoCart, ape.ReachingCart || ape.IsSelfie);
            if (ape.State == ApeState.Ground && pose.Act != IdleAct.None)
            {
                s.bits |= (uint)pose.Act << ActShift | (uint)Mathf.Clamp((int)(pose.ActAge / ActAgeStep), 0, (int)ActAgeMask) << ActAgeShift;
                s.Set(ActRight, pose.ActHand > 0);
            }
            int held = ape.Hold != null ? level.Grips.IndexOf(ape.Hold) : -1;
            s.hold = NoGrip;
            if (held >= 0)
            {
                s.Set(HasHold, true);
                s.hold = (ushort)held;
                var local = ape.Hold.ToLocal(ape.HoldPoint) / LocalStep;
                s.holdX = Short(local.x);
                s.holdY = Short(local.y);
                s.holdZ = Short(local.z);
            }
            // only the free arm of a swinging orangutan points at it
            int next = ape.State == ApeState.Swing && ape.Target != null ? level.Grips.IndexOf(ape.Target) : -1;
            s.target = NoGrip;
            if (next >= 0)
            {
                s.Set(HasTarget, true);
                s.target = (ushort)next;
                Quantize.Place(ape.TargetPoint, out s.targetX, out s.targetY, out s.targetZ);
            }
            if (ape.State == ApeState.Climb)
            {
                s.Set(HasWall, true);
                s.Set(HeldBack, ape.IsHeldBack);
                Vector3 away = ape.WallNormal;
                int tilt = Mathf.RoundToInt((Mathf.Asin(Mathf.Clamp(away.y, -1f, 1f)) / Mathf.PI + 0.5f) * ((1 << WallTiltBits) - 1));
                s.wall = (ushort)(tilt << WallTurnBits | (int)Quantize.Turn(Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg, WallTurnBits));
                ContactSupport on = ape.WallSupport != null ? ape.WallSupport.GetComponentInParent<ContactSupport>() : null;
                if (on != null && on.CanMove)
                {
                    s.Set(OnMover, true);
                    s.mover = MoverId(on);
                    Vector3 local = ContactSupport.ToLocal(on.transform, ape.transform.position) / LocalStep;
                    s.onX = Short(local.x);
                    s.onY = Short(local.y);
                    s.onZ = Short(local.z);
                }
            }
            if (ape.State == ApeState.Mantle || ape.State == ApeState.Vault)
            {
                s.Set(HasLedge, true);
                s.bits |= (uint)Mathf.RoundToInt(Mathf.Clamp01(ape.MoveShare) * ((1 << ShareBits) - 1)) << ShareShift;
                Quantize.Place(ape.LedgePoint, out s.ledgeX, out s.ledgeY, out s.ledgeZ);
            }
            return s;
        }

        public static uint MoverId(ContactSupport on) => (uint)(on.Id.Value ^ on.Id.Value >> 32);

        private static short Short(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v), short.MinValue, short.MaxValue);

        private void Set(uint flag, bool on)
        {
            if (on)
            {
                bits |= flag;
            }
        }

        /// <summary>The same in everything but the time.</summary>
        public bool ShowsTheSame(in OrangutanSnapshot o)
        {
            return x == o.x && y == o.y && z == o.z && speed == o.speed && bits == o.bits && lookYaw == o.lookYaw && lookPitch == o.lookPitch &&
                hold == o.hold && holdX == o.holdX && holdY == o.holdY && holdZ == o.holdZ &&
                target == o.target && targetX == o.targetX && targetY == o.targetY && targetZ == o.targetZ &&
                wall == o.wall && mover == o.mover && onX == o.onX && onY == o.onY && onZ == o.onZ && ledgeX == o.ledgeX && ledgeY == o.ledgeY && ledgeZ == o.ledgeZ;
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref clock);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref speed);
            io.SerializeValue(ref bits);
            io.SerializeValue(ref lookYaw);
            io.SerializeValue(ref lookPitch);
            if (Is(HasHold))
            {
                io.SerializeValue(ref hold);
                io.SerializeValue(ref holdX);
                io.SerializeValue(ref holdY);
                io.SerializeValue(ref holdZ);
            }
            if (Is(HasTarget))
            {
                io.SerializeValue(ref target);
                io.SerializeValue(ref targetX);
                io.SerializeValue(ref targetY);
                io.SerializeValue(ref targetZ);
            }
            if (Is(HasWall))
            {
                io.SerializeValue(ref wall);
                if (Is(OnMover))
                {
                    io.SerializeValue(ref mover);
                    io.SerializeValue(ref onX);
                    io.SerializeValue(ref onY);
                    io.SerializeValue(ref onZ);
                }
            }
            if (Is(HasLedge))
            {
                io.SerializeValue(ref ledgeX);
                io.SerializeValue(ref ledgeY);
                io.SerializeValue(ref ledgeZ);
            }
        }
    }
}
