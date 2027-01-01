namespace ConceptGames.FourMages
{
    /// <summary>The announcement of a party combo: which spell, who set it up and who finished it.</summary>
    public readonly struct ComboViewModel
    {
        public ComboViewModel(SpellKind spell, int setterSlot, int finisherSlot)
        {
            Spell = spell;
            SetterSlot = setterSlot;
            FinisherSlot = finisherSlot;
        }

        public SpellKind Spell { get; }
        public int SetterSlot { get; }
        public int FinisherSlot { get; }
    }
}
