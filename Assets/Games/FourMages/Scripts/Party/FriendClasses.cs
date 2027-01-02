namespace ConceptGames.FourMages
{
    /// <summary>
    /// Which class the friends of the computer take. They look at what the players brought and fill in what a good
    /// party still misses. Online only the host does this, and the result stays as it is until the run is over.
    /// </summary>
    public static class FriendClasses
    {
        /// <param name="party">One per place. Only the places without a person change.</param>
        /// <param name="wanted">What a good party has, the most important first. When it is too short, its last class goes on.</param>
        public static void Fill(HeroClass[] party, bool[] isPerson, HeroClass[] wanted)
        {
            var isCounted = new bool[party.Length];
            for (int i = 0; i < wanted.Length; i++)
            {
                if (!TryCount(party, isPerson, isCounted, wanted[i]) && !TryGive(party, isPerson, isCounted, wanted[i]))
                {
                    return;
                }
            }
            HeroClass last = wanted.Length > 0 ? wanted[wanted.Length - 1] : HeroClass.Mage;
            while (TryGive(party, isPerson, isCounted, last))
            {
            }
        }

        /// <summary>A player who is this already. Each of them counts once.</summary>
        private static bool TryCount(HeroClass[] party, bool[] isPerson, bool[] isCounted, HeroClass hero)
        {
            for (int i = 0; i < party.Length; i++)
            {
                if (isPerson[i] && !isCounted[i] && party[i] == hero)
                {
                    isCounted[i] = true;
                    return true;
                }
            }
            return false;
        }

        /// <summary>The first place of the computer that has no class yet.</summary>
        private static bool TryGive(HeroClass[] party, bool[] isPerson, bool[] isCounted, HeroClass hero)
        {
            for (int i = 0; i < party.Length; i++)
            {
                if (!isPerson[i] && !isCounted[i])
                {
                    party[i] = hero;
                    isCounted[i] = true;
                    return true;
                }
            }
            return false;
        }
    }
}
