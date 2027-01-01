namespace ConceptGames.FourMages
{
    /// <summary>The numbers of an AI mage, as its brain uses them.</summary>
    public struct AiMageSettings
    {
        public float TypeSecondsMin;
        public float TypeSecondsMax;
        public float RestSecondsMin;
        public float RestSecondsMax;
        public float StepInSeconds;
        public float AimError;
        public int BigSpellCrowd;
        public float CastRange;
        public float FormationDistance;
        public float FleeDistance;
        public int DodgeCrowd;
    }
}
