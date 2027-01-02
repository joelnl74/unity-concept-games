namespace ConceptGames.FourMages.Online
{
    /// <summary>From the party to what the lobby shows.</summary>
    public static class LobbyViewModelMapper
    {
        public static LobbyViewModel Map(PartyOnline party, LobbyTexts texts)
        {
            PartyRoom room = party.Room;
            string message = party.IsConnecting ? ConnectingText(party.Try, party.MostTries, texts) : texts.TextOf(party.Fault);
            if (room == null || party.IsConnecting)
            {
                return new LobbyViewModel(false, party.IsConnecting, message, string.Empty, false, string.Empty, party.Hero,
                    party.CanChooseHero, null);
            }
            var seats = new LobbySeatViewModel[Battle.PartySize];
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i] = MapSeat(room.SeatAt(i), i == room.OwnSlot, texts);
            }
            string hint = room.IsHost ? texts.HostHint : room.IsRunning ? texts.RunningHint : texts.GuestHint;
            return new LobbyViewModel(true, false, message, party.Code, room.IsHost, hint, party.Hero, party.CanChooseHero, seats);
        }

        /// <summary>From the second try on, the player reads that it goes on by itself.</summary>
        public static string ConnectingText(int number, int most, LobbyTexts texts)
        {
            return number > 1 ? string.Format(texts.TryingAgain, number, most) : texts.Connecting;
        }

        private static LobbySeatViewModel MapSeat(in PartySeat seat, bool isOwn, LobbyTexts texts)
        {
            string name = string.IsNullOrEmpty(seat.Name) ? texts.NamelessPlayer : seat.Name;
            return new LobbySeatViewModel(
                !seat.Player.HasValue ? texts.Computer : isOwn ? string.Format(texts.You, name) : name,
                seat.Player.HasValue ? string.Format(texts.HeroLevel, texts.NameOf(seat.Hero), seat.Progress.Level) : texts.NameOf(seat.Hero),
                seat.Hero, seat.Player.HasValue, isOwn);
        }
    }
}
