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

        void ShowName(string name);
        void Render(in LobbyViewModel viewModel);
    }
}
