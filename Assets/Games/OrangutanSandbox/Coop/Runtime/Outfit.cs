using System;
using Unity.Collections;
using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// What a player wears, by the IDs of the items, one for each place. About 60 bytes, sent when it changes and to whoever comes in
    /// later. A window that does not know an ID shows nothing there.
    /// </summary>
    public struct Outfit : INetworkSerializable, IEquatable<Outfit>
    {
        private FixedString32Bytes head, eyes, torso, back, feet;
        private bool isKnown;

        /// <summary>False until its player's window has said something.</summary>
        public bool IsKnown => isKnown;

        /// <summary>Empty for nothing.</summary>
        public FixedString32Bytes this[CosmeticSlot slot]
        {
            get => slot switch
            {
                CosmeticSlot.Head => head,
                CosmeticSlot.Eyes => eyes,
                CosmeticSlot.Torso => torso,
                CosmeticSlot.Back => back,
                CosmeticSlot.Feet => feet,
                _ => default
            };
            set
            {
                isKnown = true;
                switch (slot)
                {
                    case CosmeticSlot.Head:
                        head = value;
                        break;
                    case CosmeticSlot.Eyes:
                        eyes = value;
                        break;
                    case CosmeticSlot.Torso:
                        torso = value;
                        break;
                    case CosmeticSlot.Back:
                        back = value;
                        break;
                    case CosmeticSlot.Feet:
                        feet = value;
                        break;
                }
            }
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref isKnown);
            io.SerializeValue(ref head);
            io.SerializeValue(ref eyes);
            io.SerializeValue(ref torso);
            io.SerializeValue(ref back);
            io.SerializeValue(ref feet);
        }

        public bool Equals(Outfit other) => isKnown == other.isKnown && head == other.head && eyes == other.eyes && torso == other.torso && back == other.back && feet == other.feet;
    }
}
