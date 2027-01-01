namespace ConceptGames.FourMages.Online
{
    /// <summary>One of the four places as the lobby shows it.</summary>
    public readonly struct LobbySeatViewModel
    {
        public LobbySeatViewModel(string name, string heroName, HeroClass hero, bool isPerson, bool isOwn)
        {
            Name = name;
            HeroName = heroName;
            Hero = hero;
            IsPerson = isPerson;
            IsOwn = isOwn;
        }

        public string Name { get; }
        public string HeroName { get; }
        public HeroClass Hero { get; }
        public bool IsPerson { get; }
        public bool IsOwn { get; }
    }
}
