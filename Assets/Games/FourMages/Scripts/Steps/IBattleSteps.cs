namespace ConceptGames.FourMages
{
    /// <summary>
    /// Decides when the fight goes one step further and with which commands. Alone that is at once. Online the
    /// host decides, and everybody else follows with the same commands.
    /// </summary>
    public interface IBattleSteps
    {
        /// <summary>Called once per fixed step, with what the player at this computer wants to do.</summary>
        void Offer(in MageCommand own);

        /// <summary>
        /// Takes one step when there is one to take. Call it until it says no: a computer that fell behind
        /// takes more than one.
        /// </summary>
        bool TryStep(BattleRunner runner);
    }
}
