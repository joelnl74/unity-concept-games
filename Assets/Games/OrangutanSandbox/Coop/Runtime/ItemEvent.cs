using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>A prop was taken in hand or came to rest, 16 bytes. Sent so that it surely arrives; nothing follows until it moves again.</summary>
    public struct ItemEvent : INetworkSerializable
    {
        /// <summary>
        /// Holders: nobody, the orangutan of the sender, from there on the townspeople of the level in their order, then the gulls.
        /// Then a belonging that is with its owner: Worn plus the place (0-3), plus 4 when it is broken. GivenBack: the guest
        /// says it is the owner's again, and the host decides what they do with it.
        /// </summary>
        public const byte Nobody = 0, Orangutan = 1, FirstPerson = 2, FirstGull = 128, Worn = 200, GivenBack = 208;
        public const byte BrokenFlag = 4;
        private const byte HandledFlag = 1, BoughtFlag = 2;

        private ushort clock;
        private byte index, turn, holder, flags;
        private ushort x, y, z;
        private uint rotation;

        public ushort Clock => clock;
        public int Index => index;
        public byte Turn => turn;
        public byte Holder => holder;
        /// <summary>See PropItem.Handled. For the goods of a shop: paid for.</summary>
        public bool IsHandled => (flags & HandledFlag) != 0;
        /// <summary>The guest took it in hand over a counter and has paid. The host answers this one.</summary>
        public bool IsBought => (flags & BoughtFlag) != 0;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Quaternion Rotation => Quantize.Rotation(rotation);

        public ItemEvent(int index, byte turn, byte holder, Vector3 position, Quaternion rotation, ushort clock, bool isHandled = false, bool isBought = false)
        {
            this.index = (byte)index;
            this.turn = turn;
            this.holder = holder;
            Quantize.Place(position, out x, out y, out z);
            this.rotation = Quantize.Rotation(rotation);
            this.clock = clock;
            flags = (byte)((isHandled ? HandledFlag : 0) | (isBought ? BoughtFlag : 0));
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref clock);
            io.SerializeValue(ref index);
            io.SerializeValue(ref turn);
            io.SerializeValue(ref holder);
            io.SerializeValue(ref flags);
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref rotation);
        }
    }
}
