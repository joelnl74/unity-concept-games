using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>Who sits where and who moves the cart. Players are numbers: 0 nobody, 1 the host, 2 the guest.</summary>
    public struct SeatState : INetworkSerializable
    {
        public byte Driver, Passenger, Owner;
        /// <summary>Goes up each time somebody else moves the cart, see Turn.</summary>
        public byte Turn;
        /// <summary>The last request of the guest that this is the answer to.</summary>
        public byte Answered;

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref Driver);
            io.SerializeValue(ref Passenger);
            io.SerializeValue(ref Owner);
            io.SerializeValue(ref Turn);
            io.SerializeValue(ref Answered);
        }
    }
}
