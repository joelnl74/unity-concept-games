namespace ConceptGames.FourMages
{
    /// <summary>
    /// What an element leaves on an enemy: which element, who placed it and how long it lasts.
    /// It does not care whether a spell, a shield or an arrow placed it.
    /// </summary>
    public struct ElementMark
    {
        public Element Element;
        public int OwnerSlot;
        public float RemainingSeconds;

        public bool IsActive => RemainingSeconds > 0f;
    }
}
