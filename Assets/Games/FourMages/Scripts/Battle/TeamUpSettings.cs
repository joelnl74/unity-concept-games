namespace ConceptGames.FourMages
{
    /// <summary>The numbers of the one big spell that the whole party casts together, as the rules use them.</summary>
    public struct TeamUpSettings
    {
        /// <summary>0 means that this fight has no team-up.</summary>
        public int Steps;
        public float Radius;
        public float Range;
        public float JoinSeconds;
        public float Power;
        public float SizeShare;
        public float WarriorSizeShare;
        public float SlowSeconds;
        public float SlowSpeed;
        public float AiWaitSeconds;
        public float AiLastSeconds;
    }
}
