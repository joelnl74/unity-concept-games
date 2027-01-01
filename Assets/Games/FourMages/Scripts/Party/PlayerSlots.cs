using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Gives every player one of the four places, and with it one of the four colours. The network ID (peer ID)
    /// of the player decides, so two players never share a colour. AI mages take the places that are left.
    /// </summary>
    public sealed class PlayerSlots
    {
        /// <summary>The ID of the player at this computer as long as there is no online play.</summary>
        public const ulong LocalPeerId = 0;

        private readonly ulong?[] peers = new ulong?[Battle.PartySize];

        /// <summary>The slot that fits the ID, or the next free one. The same ID always gets its own slot back. False when the party is full.</summary>
        public bool TryJoin(ulong peerId, out int slot)
        {
            if (TryFind(peerId, out slot))
            {
                return true;
            }
            int preferred = (int)(peerId % Battle.PartySize);
            for (int i = 0; i < Battle.PartySize; i++)
            {
                slot = (preferred + i) % Battle.PartySize;
                if (!peers[slot].HasValue)
                {
                    peers[slot] = peerId;
                    return true;
                }
            }
            slot = -1;
            return false;
        }

        public void Leave(ulong peerId)
        {
            if (TryFind(peerId, out int slot))
            {
                peers[slot] = null;
            }
        }

        public List<int> TakenSlots()
        {
            var taken = new List<int>(Battle.PartySize);
            for (int i = 0; i < Battle.PartySize; i++)
            {
                if (peers[i].HasValue)
                {
                    taken.Add(i);
                }
            }
            return taken;
        }

        private bool TryFind(ulong peerId, out int slot)
        {
            for (slot = 0; slot < Battle.PartySize; slot++)
            {
                if (peers[slot] == peerId)
                {
                    return true;
                }
            }
            slot = -1;
            return false;
        }
    }
}
