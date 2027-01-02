using System;

namespace ConceptGames.FourMages.Online
{
    /// <summary>What the presenter needs from the lobby on the screen.</summary>
    public interface ILobbyView
    {
        event Action HostRequested;
        event Action<string> JoinRequested;
        event Action<string> NameEntered;
        event Action<HeroClass> HeroChosen;
        event Action StartRequested;
        event Action LeaveRequested;
        event Action AloneRequested;
        event Action BackRequested;
        event Action<string> CopyRequested;

        /// <summary>Somebody without a keyboard wants to fill in this field. The text is what it holds now.</summary>
        event Action<LobbyField, string> LettersRequested;

        void ShowName(string name);

        /// <summary>Puts a picked text in its field and goes on from there.</summary>
        void ShowPicked(LobbyField field, string text);
        void Render(in LobbyViewModel viewModel);
    }
}
