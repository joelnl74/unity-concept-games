using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>Where the window that moves the cart has it, 20 bytes.</summary>
    public struct CartSnapshot : INetworkSerializable, ITimedMotion
    {
        private const float SteerStep = 0.5f;       // degrees
        private const float StillPlace = 0.012f, StillTurn = 0.3f;      // m, degrees; its springs never stop completely
        private const uint OccupiedFlag = 1u << 30, CruisingFlag = 1u << 31;

        private ushort clock;
        private ushort x, y, z;
        private uint speed;         // 30 bits and two flags
        private ushort yaw, pitch, roll;
        private sbyte steer;
        private byte turn;

        public ushort Clock => clock;
        public byte Turn => turn;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public Quaternion Rotation => Quaternion.Euler(Quantize.Turn(pitch, 16), Quantize.Turn(yaw, 16), Quantize.Turn(roll, 16));
        public float Steer => steer * SteerStep;
        public bool IsOccupied => (speed & OccupiedFlag) != 0;
        public bool IsCruising => (speed & CruisingFlag) != 0;

        public static CartSnapshot Take(GolfCart cart, ushort clock, byte turn)
        {
            var s = new CartSnapshot { clock = clock, turn = turn };
            Quantize.Place(cart.transform.position, out s.x, out s.y, out s.z);
            s.speed = Quantize.Speed(cart.Body.linearVelocity) | (cart.Occupied ? OccupiedFlag : 0u) | (cart.Cruising ? CruisingFlag : 0u);
            var angles = cart.transform.eulerAngles;
            s.yaw = (ushort)Quantize.Turn(angles.y, 16);
            s.pitch = (ushort)Quantize.Turn(angles.x, 16);
            s.roll = (ushort)Quantize.Turn(angles.z, 16);
            s.steer = (sbyte)Mathf.Clamp(Mathf.RoundToInt(cart.Steer / SteerStep), -127, 127);
            return s;
        }

        /// <summary>Nothing anybody would notice has changed.</summary>
        public bool ShowsTheSame(in CartSnapshot o)
        {
            return turn == o.turn && steer == o.steer && IsOccupied == o.IsOccupied && IsCruising == o.IsCruising && Velocity.sqrMagnitude < 0.01f && o.Velocity.sqrMagnitude < 0.01f &&
                (Position - o.Position).sqrMagnitude < StillPlace * StillPlace && Quaternion.Angle(Rotation, o.Rotation) < StillTurn;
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
            io.SerializeValue(ref turn);
        }
    }
}
