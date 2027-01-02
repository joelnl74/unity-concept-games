using System;

namespace ConceptGames.FourMages
{
    /// <summary>What the presenter may ask of the screen. The tests use a fake one.</summary>
    public interface IBattleHudView
    {
        event Action RestartRequested;

        /// <summary>A name of a spell or an element is on the screen.</summary>
        bool IsAnnouncing { get; }

        void Render(in BattleHudViewModel viewModel);

        void Announce(in ComboViewModel combo);

        void AnnounceTeamUp(SpellKind spell);

        /// <summary>A new mage can use one more element.</summary>
        void AnnounceElement(Element opened);

        /// <summary>The player of this computer made a secret spell for the first time.</summary>
        void AnnounceFound(SpellKind secret, int foundCount);

        void ShowResults(bool isWon, in ResultsViewModel results);
    }
}
