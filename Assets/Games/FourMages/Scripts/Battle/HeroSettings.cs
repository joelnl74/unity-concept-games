namespace ConceptGames.FourMages
{
    /// <summary>One place in the party: the class and its numbers.</summary>
    public readonly struct HeroSettings
    {
        public HeroSettings(HeroClass heroClass, in MageSettings numbers, in HeroProgress progress = default, float damageShare = 1f)
        {
            Progress = progress;
            DamageShare = damageShare;
            Class = heroClass;
            Numbers = numbers;
        }

        public HeroClass Class { get; }
        public MageSettings Numbers { get; }
        public HeroProgress Progress { get; }

        /// <summary>1 is plain. It grows with the level.</summary>
        public float DamageShare { get; }
    }
}
