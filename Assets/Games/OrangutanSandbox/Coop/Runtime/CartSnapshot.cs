using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>Where the host has the cart, 18 bytes.</summary>
    public struct CartSnapshot : INetworkSerializable, ITimedMotion
    {
        private const float SteerStep = 0.5f;       // degrees
        private const uint OccupiedFlag = 1u << 30, CruisingFlag = 1u << 31;

        private ushort clock;
        private ushort x, y, z;
        private uint speed;         // 30 bits and two flags
        private ushort yaw, pitch, roll;
        private sbyte steer;

        public ushort Clock => clock;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public Quaternion Rotation => Quaternion.Euler(Quantize.Turn(pitch, 16), Quantize.Turn(yaw, 16), Quantize.Turn(roll, 16));
        public float Steer => steer * SteerStep;
        public bool IsOccupied => (speed & OccupiedFlag) != 0;
        public bool IsCruising => (speed & CruisingFlag) != 0;

        public static CartSnapshot Take(GolfCart cart, ushort clock)
        {
            var s = new CartSnapshot { clock = clock };
            Quantize.Place(cart.transform.position, out s.x, out s.y, out s.z);
            s.speed = Quantize.Speed(cart.Body.linearVelocity) | (cart.Occupied ? OccupiedFlag : 0u) | (cart.Cruising ? CruisingFlag : 0u);
            var turn = cart.transform.eulerAngles;
            s.yaw = (ushort)Quantize.Turn(turn.y, 16);
            s.pitch = (ushort)Quantize.Turn(turn.x, 16);
            s.roll = (ushort)Quantize.Turn(turn.z, 16);
            s.steer = (sbyte)Mathf.Clamp(Mathf.RoundToInt(cart.Steer / SteerStep), -127, 127);
            return s;
        }

        public bool ShowsTheSame(in CartSnapshot o)
        {
            return x == o.x && y == o.y && z == o.z && speed == o.speed && yaw == o.yaw && pitch == o.pitch && roll == o.roll && steer == o.steer;
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref clock);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref speed);
            io.SerializeValue(ref yaw);
            io.SerializeValue(ref pitch);
            io.SerializeValue(ref roll);
            io.SerializeValue(ref steer);
        }
    }
}
