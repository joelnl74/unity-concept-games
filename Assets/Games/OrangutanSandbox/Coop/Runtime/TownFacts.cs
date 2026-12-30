using System;
using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// What the host's town knows and everybody should: told whenever it changes, and to whoever comes in later. Another number of
    /// this kind is one more field here and one line each in CoopProgress. The time of day has its own, see CoopDayTime.
    /// </summary>
    public struct TownFacts : INetworkSerializable, IEquatable<TownFacts>
    {
        public ushort Knocked;
        public bool IsJobDone;

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref Knocked);
            io.SerializeValue(ref IsJobDone);
        }

        public bool Equals(TownFacts other) => Knocked == other.Knocked && IsJobDone == other.IsJobDone;
    }
}
