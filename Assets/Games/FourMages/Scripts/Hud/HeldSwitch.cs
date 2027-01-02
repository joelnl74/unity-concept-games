namespace ConceptGames.FourMages
{
    /// <summary>On at once, and off only after a moment of rest, so that a panel does not blink while figures walk past it.</summary>
    public struct HeldSwitch
    {
        private float restSeconds;

        public bool Show(bool isWanted, float holdSeconds, float deltaSeconds)
        {
            restSeconds = isWanted ? holdSeconds : restSeconds - deltaSeconds;
            return isWanted || restSeconds > 0f;
        }
    }
}
