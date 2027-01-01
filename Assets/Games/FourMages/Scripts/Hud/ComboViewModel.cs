namespace ConceptGames.FourMages
{
    /// <summary>The announcement of a party combo: which spell, who set it up and who finished it.</summary>
    public readonly struct ComboViewModel
    {
        public ComboViewModel(SpellKind spell, int setterSlot, int finisherSlot, int marks)
        {
            Spell = spell;
            SetterSlot = setterSlot;
            FinisherSlot = finisherSlot;
            Marks = marks;
        }

        public SpellKind Spell { get; }
        public int SetterSlot { get; }
        public int FinisherSlot { get; }

        /// <summary>How many marks of friends went into it. More marks make it stronger.</summary>
        public int Marks { get; }
    }
}
