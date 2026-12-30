using System;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>What the guest's camera shows, 12 bytes. The host needs it to know when nobody is looking.</summary>
    public struct CameraReport : INetworkSerializable, IEquatable<CameraReport>
    {
        private const float AspectSteps = 50f;      // up to 5.1 by 1
        private const float Narrowest = 1f, Widest = 170f;      // degrees

        private ushort x, y, z;
        private uint turn;
        private byte fieldOfView, aspect;

        public PlayerView View => new PlayerView(Quantize.Place(x, y, z), Quantize.Rotation(turn), Mathf.Clamp(fieldOfView, Narrowest, Widest), Mathf.Max((byte)1, aspect) / AspectSteps);

        public CameraReport(in PlayerView view)
        {
            Quantize.Place(view.Eye, out x, out y, out z);
            turn = Quantize.Rotation(view.Turn);
            // rounded up: rather a little more in view than a little less
            fieldOfView = (byte)Mathf.CeilToInt(Mathf.Clamp(view.FieldOfView, Narrowest, Widest));
            aspect = (byte)Mathf.CeilToInt(Mathf.Clamp(view.Aspect * AspectSteps, 1f, byte.MaxValue));
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref turn);
            io.SerializeValue(ref fieldOfView);
            io.SerializeValue(ref aspect);
        }

        public bool Equals(CameraReport o)
        {
            return x == o.x && y == o.y && z == o.z && turn == o.turn && fieldOfView == o.fieldOfView && aspect == o.aspect;
        }
    }
}
