namespace ConceptGames.FourMages
{
    /// <summary>
    /// How far somebody is with the class they play: whole numbers only, so it can travel to other computers. What
    /// comes from outside goes through <see cref="Clamped"/> first.
    /// </summary>
    public readonly struct HeroProgress
    {
        public const int MostLevels = 4;
        public const int TalentsPerClass = 3;

        /// <param name="talents">One bit for every talent.</param>
        public HeroProgress(int level, int talents)
        {
            Level = level;
            Talents = talents;
        }

        /// <summary>From 1. 0 is the same as 1.</summary>
        public int Level { get; }
        public int Talents { get; }

        /// <summary>One point for every level after the first.</summary>
        public int PointsLeft => (Level > 1 ? Level - 1 : 0) - CountTalents();

        public bool Has(Talent talent) => (Talents & (1 << (int)talent)) != 0;

        public HeroProgress With(Talent talent) => new HeroProgress(Level, Talents | (1 << (int)talent));

        public static Talent TalentOf(HeroClass hero, int path) => (Talent)((int)hero * TalentsPerClass + path);

        /// <summary>Never a higher level than there is, a talent of the other class, or more talents than points.</summary>
        public HeroProgress Clamped(HeroClass hero)
        {
            int level = Level < 1 ? 1 : Level > MostLevels ? MostLevels : Level;
            var clean = new HeroProgress(level, 0);
            for (int i = 0; i < TalentsPerClass; i++)
            {
                Talent talent = TalentOf(hero, i);
                if (Has(talent) && clean.PointsLeft > 0)
                {
                    clean = clean.With(talent);
                }
            }
            return clean;
        }

        /// <summary>
        /// The whole party at the start of a run. Whoever the computer plays gets the lowest level of the players and
        /// no talents. Online only the host does this, and everybody else uses its result.
        /// </summary>
        /// <param name="players">One per slot. What is there for a slot without a person does not matter.</param>
        public static HeroProgress[] FillParty(HeroProgress[] players, bool[] isPerson, HeroClass[] classes)
        {
            int lowest = MostLevels;
            var party = new HeroProgress[players.Length];
            for (int i = 0; i < party.Length; i++)
            {
                party[i] = players[i].Clamped(classes[i]);
                lowest = isPerson[i] && party[i].Level < lowest ? party[i].Level : lowest;
            }
            for (int i = 0; i < party.Length; i++)
            {
                party[i] = isPerson[i] ? party[i] : new HeroProgress(lowest, 0);
            }
            return party;
        }

        private int CountTalents()
        {
            int count = 0;
            for (int left = Talents; left != 0; left &= left - 1)
            {
                count++;
            }
            return count;
        }
    }
}
