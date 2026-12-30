using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Several reports of the same moment in one message. The room for them is used again for the next one, so nothing is
    /// allocated; read a received batch before the next message comes in, which is what a remote call does anyway.
    /// </summary>
    public struct Batch<T> : INetworkSerializable where T : unmanaged, INetworkSerializable
    {
        /// <summary>Fits into one packet for reports of up to 24 bytes.</summary>
        public const int Most = 48;

        private static readonly T[] outgoing = new T[Most], incoming = new T[Most];

        private ushort clock;
        private byte count;

        public ushort Clock => clock;
        public int Count => count;
        public bool IsFull => count == Most;
        /// <summary>Of a batch that came in.</summary>
        public T this[int i] => incoming[i];

        public Batch(ushort clock)
        {
            this.clock = clock;
            count = 0;
        }

        public void Add(in T report) => outgoing[count++] = report;

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref clock);
            io.SerializeValue(ref count);
            if (count > Most)
            {
                count = Most;
            }
            for (int i = 0; i < count; i++)
            {
                if (io.IsReader)
                {
                    incoming[i].NetworkSerialize(io);
                }
                else
                {
                    outgoing[i].NetworkSerialize(io);
                }
            }
        }
    }
}
