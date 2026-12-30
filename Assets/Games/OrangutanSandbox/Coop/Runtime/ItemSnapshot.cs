using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>Where a moving prop is, 16 bytes. The clock is told once for all of a message.</summary>
    public struct ItemSnapshot : INetworkSerializable, ITimedMotion
    {
        private byte index, turn;
        private ushort x, y, z;
        private uint rotation, speed;

        public ushort Clock { get; set; }
        public int Index => index;
        public byte Turn => turn;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public Quaternion Rotation => Quantize.Rotation(rotation);

        public ItemSnapshot(int index, byte turn, Vector3 position, Quaternion rotation, Vector3 velocity, ushort clock)
        {
            this.index = (byte)index;
            this.turn = turn;
            Quantize.Place(position, out x, out y, out z);
            this.rotation = Quantize.Rotation(rotation);
            speed = Quantize.Speed(velocity);
            Clock = clock;
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref index);
            io.SerializeValue(ref turn);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref rotation);
            io.SerializeValue(ref speed);
        }
    }
}
