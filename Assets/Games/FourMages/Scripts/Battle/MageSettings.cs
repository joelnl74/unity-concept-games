namespace ConceptGames.FourMages
{
    /// <summary>The numbers of a mage, as the rules use them.</summary>
    public struct MageSettings
    {
        public float Health;
        public float Radius;
        /// <summary>The computer keeps its mages this far from everybody else, metres between the middles.</summary>
        public float FriendRoom;
        public float Speed;
        public float CastSeconds;
        public float CastSpeedShare;
        public float DodgeSpeed;
        public float DodgeSeconds;
        public float DodgeWaitSeconds;
        public float HurtSafeSeconds;
        public float ReviveSeconds;
        public float ReviveRange;
        public float RevivedHealthShare;
        public float WaveHealShare;
    }
}
