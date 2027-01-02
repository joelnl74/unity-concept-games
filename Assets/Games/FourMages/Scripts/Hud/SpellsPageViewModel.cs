using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>The page with the spells that you have found. It never names one that you have not.</summary>
    public readonly struct SpellsPageViewModel
    {
        public SpellsPageViewModel(IReadOnlyList<SpellRowViewModel> rows, int total)
        {
            Rows = rows;
            Total = total;
        }

        public IReadOnlyList<SpellRowViewModel> Rows { get; }
        public int Total { get; }

        /// <summary>How many are still missing. Which ones is for the player to find out.</summary>
        public int EmptyCount => Total - Rows.Count;
    }
}
