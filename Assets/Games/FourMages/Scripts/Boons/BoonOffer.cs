using System;
using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>Lays out a few upgrades for one hero to choose from. What was taken does not come back in the same run.</summary>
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
        private HeroClass hero;

        /// <param name="lockSeconds">Keys do nothing for so long, or the last key of a fight would choose.</param>
        public BoonOffer(BoonSettings[] boons, float lockSeconds, Random random)
        {
            this.boons = boons;
            this.lockSeconds = lockSeconds;
            this.random = random;
            isTaken = new bool[boons.Length];
        }

        public bool IsOpen { get; private set; }

        /// <summary>Open, and the keys work again.</summary>
        public bool CanTake => IsOpen && lockedFor <= 0f;

        /// <summary>Whether you may still ask for three others.</summary>
        public bool CanSwap { get; private set; }

        public BoonSettings this[int choice] => boons[shown[choice]];

        /// <summary>What was taken, and what lies open now, as one number. Two computers compare it.</summary>
        public int Checksum
        {
            get
            {
                unchecked
                {
                    int sum = IsOpen ? 1 : 0;
                    foreach (bool wasTaken in isTaken)
                    {
                        sum = sum * 31 + (wasTaken ? 1 : 0);
                    }
                    for (int i = 0; IsOpen && i < Choices; i++)
                    {
                        sum = sum * 31 + shown[i];
                    }
                    return sum;
                }
            }
        }

        /// <summary>Does nothing when there are too few left to choose from.</summary>
        public void Open(HeroClass hero, bool canSwap)
        {
            this.hero = hero;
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
            if (!CanTake || choice < 0 || choice >= Choices)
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
            if (!CanTake || !CanSwap)
            {
                return;
            }
            CanSwap = false;
            TryDeal(true);
        }

        private int CountFree()
        {
            int free = 0;
            for (int i = 0; i < boons.Length; i++)
            {
                free += IsFree(i) ? 1 : 0;
            }
            return free;
        }

        private bool IsFree(int index) => !isTaken[index] && IsFor(boons[index].user, hero);

        private static bool IsFor(BoonUser user, HeroClass hero)
        {
            return user == BoonUser.Everybody || (user == BoonUser.Warrior) == (hero == HeroClass.Warrior);
        }

        /// <param name="wantsOthers">The ones you see now only come back when there are not enough others.</param>
        private bool TryDeal(bool wantsOthers)
        {
            pool.Clear();
            for (int i = 0; i < boons.Length; i++)
            {
                if (IsFree(i) && !(wantsOthers && Array.IndexOf(shown, i) >= 0))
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
