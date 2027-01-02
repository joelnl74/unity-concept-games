using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The upgrades of a run: everybody chooses for themselves. The computer chooses for its own heroes at once. For a
    /// player who keeps the others waiting, or who dropped out, it does so after a while.
    /// </summary>
    public sealed class PartyBoons
    {
        private readonly BoonOffer[] offers = new BoonOffer[Battle.PartySize];
        private readonly Random random;
        private readonly float waitSeconds;

        /// <summary>A player sat here when the upgrades came. Who drops out may still come back and choose.</summary>
        private readonly bool[] isPlayers = new bool[Battle.PartySize];

        /// <summary>How long each of them keeps the others waiting, seconds.</summary>
        private readonly float[] waited = new float[Battle.PartySize];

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

        public BoonOffer this[int slot] => offers[slot];

        public void Open(Mage[] mages, bool canSwap)
        {
            foreach (Mage mage in mages)
            {
                offers[mage.Slot].Open(mage.Class, canSwap);
                isPlayers[mage.Slot] = mage.IsHuman;
                waited[mage.Slot] = 0f;
            }
        }

        /// <summary>Call it before <see cref="TryTakeForAbsent"/>.</summary>
        public void Tick(Mage[] mages, float deltaSeconds)
        {
            bool isSomebodyReady = false;
            foreach (Mage mage in mages)
            {
                offers[mage.Slot].Tick(deltaSeconds);
                isPlayers[mage.Slot] |= mage.IsHuman;
                isSomebodyReady |= mage.IsHuman && !offers[mage.Slot].IsOpen;
            }
            foreach (Mage mage in mages)
            {
                // Alone, or while everybody still reads, nobody is in a hurry
                bool isLate = IsPlayerChoosing(mage.Slot) && (isSomebodyReady || !mage.IsHuman);
                waited[mage.Slot] = isLate ? waited[mage.Slot] + deltaSeconds : 0f;
            }
        }

        /// <summary>What the computer chooses for this hero: one of its own, or that of a player who is too late.</summary>
        public bool TryTakeForAbsent(Mage mage, out BoonSettings taken)
        {
            taken = default;
            bool isAbsent = !isPlayers[mage.Slot] || waited[mage.Slot] >= waitSeconds;
            return isAbsent && offers[mage.Slot].CanTake && offers[mage.Slot].TryTake(random.Next(BoonOffer.Choices), out taken);
        }

        /// <summary>
        /// Somebody waits, as this player sees it: the others for you while you choose, and after that you for them.
        /// </summary>
        /// <param name="secondsLeft">Before the computer chooses for the last one who is late.</param>
        public bool IsWaiting(int slot, out float secondsLeft)
        {
            secondsLeft = 0f;
            bool isWaiting = false;
            for (int i = 0; i < offers.Length; i++)
            {
                bool isSeen = i == slot || !offers[slot].IsOpen;
                if (isSeen && IsPlayerChoosing(i) && waited[i] > 0f)
                {
                    isWaiting = true;
                    secondsLeft = Math.Max(secondsLeft, waitSeconds - waited[i]);
                }
            }
            return isWaiting;
        }

        private bool IsPlayerChoosing(int slot) => isPlayers[slot] && offers[slot].IsOpen;
    }
}
