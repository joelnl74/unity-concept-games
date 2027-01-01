namespace ConceptGames.FourMages.Online
{
    /// <summary>What a message between two computers is about.</summary>
    public enum PartyMessage : byte
    {
        /// <summary>Guest to host: what I do now.</summary>
        Commands,
        /// <summary>Host to guest: what everybody did, step by step.</summary>
        Steps,
        /// <summary>Guest to host: I am in the dungeon, or I got out of step. Send me the whole fight.</summary>
        NeedState,
        /// <summary>Host to guest: the whole fight at one moment.</summary>
        State,
        /// <summary>Guest to host: my name and my class.</summary>
        Seat,
        /// <summary>Host to guest: who sits where.</summary>
        Lobby,
        /// <summary>Host to guest: go into the dungeon.</summary>
        Start,
        /// <summary>Host to guest: the run is over, back to the lobby.</summary>
        BackToLobby
    }
}
