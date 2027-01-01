namespace ConceptGames.FourMages.Online
{
    /// <summary>Exactly what the lobby shows.</summary>
    public readonly struct LobbyViewModel
    {
        public LobbyViewModel(bool isInParty, bool isConnecting, string message, string code, bool canStart, string hint,
            HeroClass hero, bool canChooseHero, LobbySeatViewModel[] seats)
        {
            IsInParty = isInParty;
            IsConnecting = isConnecting;
            Message = message;
            Code = code;
            CanStart = canStart;
            Hint = hint;
            Hero = hero;
            CanChooseHero = canChooseHero;
            Seats = seats;
        }

        public bool IsInParty { get; }
        public bool IsConnecting { get; }
        public string Message { get; }

        /// <summary>Empty for a guest: the host hands it out.</summary>
        public string Code { get; }
        public bool CanStart { get; }
        public string Hint { get; }
        public HeroClass Hero { get; }
        public bool CanChooseHero { get; }
        public LobbySeatViewModel[] Seats { get; }
    }
}
