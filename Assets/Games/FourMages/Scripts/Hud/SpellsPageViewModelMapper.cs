using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    public static class SpellsPageViewModelMapper
    {
        public static SpellsPageViewModel Map(FoundSpells found)
        {
            var rows = new List<SpellRowViewModel>();
            foreach (SpellGuideEntry entry in SpellGuide.All)
            {
                if (found.Has(entry.Spell))
                {
                    rows.Add(new SpellRowViewModel(entry.Spell, entry.Casts));
                }
            }
            return new SpellsPageViewModel(rows, FoundSpells.Total);
        }
    }
}
