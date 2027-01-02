using System;
using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>Lays out a few upgrades to choose from. What was taken does not come back in the same run.</summary>
    public sealed class BoonOffer
    {
        public const int Choices = 3;

        private readonly BoonSettings[] boons;
        private readonly Random random;
        private readonly bool[] isTaken;
        private readonly int[] shown = new int[Choices];
        private readonly List<int> pool = new List<int>();
        private readonly float lockSeconds;
        private float lockedFor;

        /// <param name="lockSeconds">Keys do nothing for so long, or the last key of a fight would choose.</param>
        /// <param name="hasWarrior">Without one, upgrades for weapons never come.</param>
        public BoonOffer(BoonSettings[] boons, float lockSeconds, Random random, bool hasWarrior = false)
        {
            this.boons = boons;
            this.lockSeconds = lockSeconds;
            this.random = random;
            isTaken = System.Array.ConvertAll(boons, boon => boon.kind == BoonKind.ThirstyBlade && !hasWarrior);
        }

        public bool IsOpen { get; private set; }

        /// <summary>Whether you may still ask for three others.</summary>
        public bool CanSwap { get; private set; }

        public BoonSettings this[int choice] => boons[shown[choice]];

        /// <summary>Does nothing when there are too few left to choose from.</summary>
        public void Open(bool canSwap)
        {
            if (IsOpen || !TryDeal(false))
            {
                return;
            }
            IsOpen = true;
            CanSwap = canSwap && CountFree() > Choices;
            lockedFor = lockSeconds;
        }

        public void Tick(float deltaSeconds) => lockedFor -= deltaSeconds;

        public bool TryTake(int choice, out BoonSettings taken)
        {
            taken = default;
            if (!IsOpen || lockedFor > 0f || choice < 0 || choice >= Choices)
            {
                return false;
            }
            taken = this[choice];
            isTaken[shown[choice]] = true;
            IsOpen = false;
            return true;
        }

        public void Swap()
        {
            if (!IsOpen || !CanSwap || lockedFor > 0f)
            {
                return;
            }
            CanSwap = false;
            TryDeal(true);
        }

        private int CountFree()
        {
            int free = 0;
            foreach (bool taken in isTaken)
            {
                free += taken ? 0 : 1;
            }
            return free;
        }

        /// <param name="wantsOthers">The ones you see now only come back when there are not enough others.</param>
        private bool TryDeal(bool wantsOthers)
        {
            pool.Clear();
            for (int i = 0; i < boons.Length; i++)
            {
                if (!isTaken[i] && !(wantsOthers && Array.IndexOf(shown, i) >= 0))
                {
                    pool.Add(i);
                }
            }
            for (int i = 0; wantsOthers && pool.Count < Choices && i < Choices; i++)
            {
                pool.Add(shown[i]);
            }
            if (pool.Count < Choices)
            {
                return false;
            }
            for (int i = 0; i < Choices; i++)
            {
                int pick = random.Next(pool.Count);
                shown[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            return true;
        }
    }
}
