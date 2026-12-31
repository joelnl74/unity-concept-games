using System;
using Unity.Collections;
using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// One thing about the home of the host, by lasting IDs: an upgrade that is built, the variant of a spot, or what hangs on a
    /// hook. At most about 70 bytes. IDs can be 29 letters long; the project check looks after that.
    /// </summary>
    public struct HomeLine : INetworkSerializable, IEquatable<HomeLine>
    {
        /// <summary>The spot or the hook. Empty for an upgrade.</summary>
        public FixedString32Bytes Place;
        public FixedString32Bytes Item;
        public bool IsStored;

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref Place);
            io.SerializeValue(ref Item);
            io.SerializeValue(ref IsStored);
        }

        public bool Equals(HomeLine other) => IsStored == other.IsStored && Place == other.Place && Item == other.Item;
    }
}
