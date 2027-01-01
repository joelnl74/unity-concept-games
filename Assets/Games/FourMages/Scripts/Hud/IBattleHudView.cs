using System;

namespace ConceptGames.FourMages
{
    /// <summary>What the presenter may ask of the screen. The tests use a fake one.</summary>
    public interface IBattleHudView
    {
        event Action RestartRequested;

        void Render(in BattleHudViewModel viewModel);

        void Announce(in ComboViewModel combo);

        void AnnounceTeamUp(SpellKind spell);

        void ShowResults(bool isWon, in ResultsViewModel results);
    }
}
