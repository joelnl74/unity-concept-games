using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The upgrades of a run: everybody chooses for themselves. The computer chooses for its own heroes at once, and
    /// for a player who keeps the others waiting too long.
    /// </summary>
    public sealed class PartyBoons
    {
        private readonly BoonOffer[] offers = new BoonOffer[Battle.PartySize];
        private readonly Random random;
        private readonly float waitSeconds;
        private float waited;

        /// <param name="lockSeconds">Keys do nothing for so long, or the last key of a fight would choose.</param>
        /// <param name="waitSeconds">How long a player who has chosen waits for the others.</param>
        public PartyBoons(BoonSettings[] boons, float lockSeconds, float waitSeconds, Random random)
        {
            this.random = random;
            this.waitSeconds = waitSeconds;
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new BoonOffer(boons, lockSeconds, random);
            }
        }

        /// <summary>Somebody still has to choose.</summary>
        public bool IsOpen
        {
            get
            {
                foreach (BoonOffer offer in offers)
                {
                    if (offer.IsOpen)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>A player has chosen and waits for another one.</summary>
        public bool IsWaiting { get; private set; }

        /// <summary>Before the computer chooses for who is late. Only counts while somebody waits.</summary>
        public float SecondsLeft => Math.Max(0f, waitSeconds - waited);

        public BoonOffer this[int slot] => offers[slot];

        public void Open(Mage[] mages, bool canSwap)
        {
            waited = 0f;
            IsWaiting = false;
            foreach (Mage mage in mages)
            {
                offers[mage.Slot].Open(mage.Class, canSwap);
            }
        }

        /// <summary>Call it before <see cref="TryTakeForAbsent"/>.</summary>
        public void Tick(Mage[] mages, float deltaSeconds)
        {
            bool isSomebodyReady = false;
            bool isSomebodyLate = false;
            foreach (Mage mage in mages)
            {
                BoonOffer offer = offers[mage.Slot];
                offer.Tick(deltaSeconds);
                isSomebodyReady |= mage.IsHuman && !offer.IsOpen;
                isSomebodyLate |= mage.IsHuman && offer.IsOpen;
            }
            // Alone, or while everybody still reads, nobody is in a hurry
            IsWaiting = isSomebodyReady && isSomebodyLate;
            waited += IsWaiting ? deltaSeconds : 0f;
        }

        /// <summary>What the computer chooses for this hero: one of its own, or that of a player who is too late.</summary>
        public bool TryTakeForAbsent(Mage mage, out BoonSettings taken)
        {
            taken = default;
            bool isAbsent = !mage.IsHuman || (IsWaiting && waited >= waitSeconds);
            return isAbsent && offers[mage.Slot].CanTake && offers[mage.Slot].TryTake(random.Next(BoonOffer.Choices), out taken);
        }
    }
}
