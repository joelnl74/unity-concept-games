namespace ConceptGames.FourMages
{
    /// <summary>One place in the party: the class and its numbers.</summary>
    public readonly struct HeroSettings
    {
        public HeroSettings(HeroClass heroClass, in MageSettings numbers)
        {
            Class = heroClass;
            Numbers = numbers;
        }

        public HeroClass Class { get; }
        public MageSettings Numbers { get; }
    }
}
