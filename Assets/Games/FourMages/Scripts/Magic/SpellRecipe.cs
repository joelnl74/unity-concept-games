namespace ConceptGames.FourMages
{
    /// <summary>What a set of elements makes.</summary>
    public readonly struct SpellRecipe
    {
        public SpellRecipe(SpellKind spell, bool isCharged)
        {
            Spell = spell;
            IsCharged = isCharged;
        }

        public SpellKind Spell { get; }

        /// <summary>A mixed pair with one of its elements doubled: the same spell, but stronger.</summary>
        public bool IsCharged { get; }
    }
}
