using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The ways to each of the four mages, for small and for large bodies.</summary>
    public sealed class PartyPaths
    {
        private const float SmallRadius = 0.4f;
        private const float LargeRadius = 0.7f;

        private readonly PathField[] small = new PathField[Battle.PartySize];
        private readonly PathField[] large = new PathField[Battle.PartySize];
        private int next;

        public PartyPaths(WalkGrid grid, Mage[] mages)
        {
            for (int i = 0; i < small.Length; i++)
            {
                small[i] = new PathField(grid, SmallRadius);
                large[i] = new PathField(grid, LargeRadius);
                small[i].Aim(mages[i].Position);
                large[i].Aim(mages[i].Position);
            }
        }

        /// <summary>One mage per step: a way that is a few hundredths of a second old is good enough.</summary>
        public void Tick(Mage[] mages)
        {
            Vector2 place = mages[next].Position;
            small[next].Aim(place);
            large[next].Aim(place);
            next = (next + 1) % mages.Length;
        }

        public Vector2 DirectionTo(int slot, Vector2 from, float radius, bool isMage)
        {
            return (!isMage && radius > SmallRadius + 0.01f ? large : small)[slot].DirectionFrom(from, isMage);
        }
    }
}
