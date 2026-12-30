using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Everything the pose needs to draw an orangutan somewhere else: 18 bytes, 8 more while it holds or reaches for something
    /// and 8 more while it swings and points at the next hold. Holds are numbers in the list of the level, which is the same in
    /// both windows because the session only accepts the same version.
    /// </summary>
    public struct OrangutanSnapshot : INetworkSerializable, ITimedMotion
    {
        private const ushort NoGrip = ushort.MaxValue;
        private const int FacingBits = 11, FacingShift = 21;
        private const float LocalStep = 0.002f;     // m on the hold itself; bars are shorter than 65 m

        private ushort clock;
        private ushort x, y, z;
        private uint speed;         // 30 bits, and 2 for the way it hangs
        private uint bits;          // 0-3 state, 4 right hand, 5.. flags, 21.. facing
        private byte lookYaw, lookPitch;
        private ushort hold, target;
        private short holdX, holdY, holdZ;
        private ushort targetX, targetY, targetZ;

        private const uint StateMask = 15u, RightHand = 1u << 4, Blow = 1u << 5, Hard = 1u << 6, ToCart = 1u << 7, IntoCart = 1u << 8, HasHold = 1u << 9, HasTarget = 1u << 10;

        public ushort Clock => clock;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public ApeState State => (ApeState)(bits & StateMask);
        public int HandSide => Is(RightHand) ? 1 : -1;
        public bool Blowing => Is(Blow);
        public bool LandedHard => Is(Hard);
        public bool CartTargeted => Is(ToCart);
        public bool ReachingCart => Is(IntoCart);
        public float Facing => Quantize.Turn(bits >> FacingShift, FacingBits);
        public int GrabStyle => (int)(speed >> 30);
        public float LookYaw => Quantize.Turn(lookYaw, 8);
        public float LookPitch => (sbyte)lookPitch;
        public int HoldIndex => Is(HasHold) ? hold : -1;
        public Vector3 HoldLocal => new Vector3(holdX, holdY, holdZ) * LocalStep;
        public int TargetIndex => Is(HasTarget) ? target : -1;
        public Vector3 TargetPoint => Quantize.Place(targetX, targetY, targetZ);

        private bool Is(uint flag) => (bits & flag) != 0;

        /// <summary>A state this build knows. Places and speeds cannot be out of range.</summary>
        public bool IsValid(int grips) => (bits & StateMask) <= (uint)ApeState.Flop && HoldIndex < grips && TargetIndex < grips;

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
            s.Set(Blow, ape.Blowing);
            s.Set(Hard, ape.LandedHard);
            s.Set(ToCart, ape.CartTargeted);
            s.Set(IntoCart, ape.ReachingCart);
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
            return s;
        }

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
                target == o.target && targetX == o.targetX && targetY == o.targetY && targetZ == o.targetZ;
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
        }
    }
}
