using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>What a gull does from this moment on, where it is and where it spends the night, 14 bytes. Enough to fly it in the other window until the next one.</summary>
    public struct GullReport : INetworkSerializable
    {
        private const byte NoPrey = 255, NoRoost = 255, StruckFlag = 128;

        private byte index, mode, prey, roost;
        private ushort x, y, z;
        private uint speed;

        public int Index => index;
        public Gull.Mode Mode => (Gull.Mode)(mode & ~StruckFlag);
        public bool IsStruck => (mode & StruckFlag) != 0;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        /// <summary>The prop it is after, or -1.</summary>
        public int Prey => prey == NoPrey ? -1 : prey;

        /// <summary>Its number in GullFlock.Roosts, or -1.</summary>
        public int Roost => roost == NoRoost ? -1 : roost;

        public GullReport(int index, Gull gull, int prey, int roost)
        {
            this.index = (byte)index;
            this.prey = prey < 0 ? NoPrey : (byte)prey;
            this.roost = roost < 0 ? NoRoost : (byte)roost;
            mode = (byte)((int)gull.Now | (gull.IsStruck ? StruckFlag : 0));
            Quantize.Place(gull.transform.position, out x, out y, out z);
            speed = Quantize.Speed(gull.Velocity);
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref index);
            io.SerializeValue(ref mode);
            io.SerializeValue(ref prey);
            io.SerializeValue(ref roost);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref speed);
        }
    }
}
