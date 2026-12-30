using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>A grab, a landing or another key moment of a player, 15 bytes.</summary>
    public struct MomentReport : INetworkSerializable
    {
        private const float StrengthStep = 0.25f;

        private ushort clock;
        private byte kind;          // moment, and 128 for the special version of it
        private ushort x, y, z;
        private uint speed;
        private byte strength;

        public ushort Clock => clock;
        public bool IsValid => (kind & 127) <= (int)Moment.CartImpact;

        public MomentReport(in SandboxFeedback.Report r, ushort at)
        {
            clock = at;
            kind = (byte)((int)r.Moment | (r.IsSpecial ? 128 : 0));
            Quantize.Place(r.Point, out x, out y, out z);
            speed = Quantize.Speed(r.Velocity);
            strength = (byte)Mathf.Clamp(Mathf.RoundToInt(r.Strength / StrengthStep), 0, 255);
        }

        public SandboxFeedback.Report Read()
        {
            return new SandboxFeedback.Report((Moment)(kind & 127), Quantize.Place(x, y, z), Quantize.Speed(speed), strength * StrengthStep, (kind & 128) != 0);
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref clock);
            io.SerializeValue(ref kind);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref speed);
            io.SerializeValue(ref strength);
        }
    }
}
