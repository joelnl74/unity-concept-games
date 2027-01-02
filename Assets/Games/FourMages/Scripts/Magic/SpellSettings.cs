namespace ConceptGames.FourMages
{
    /// <summary>The numbers of one spell, as the rules use them.</summary>
    public struct SpellSettings
    {
        public SpellKind Kind;
        public float Damage;
        public float Radius;
        public float AroundRadius;
        public float Push;
        public float Range;
        public float FlightSpeed;
        public bool FliesOver;
        public int ChainJumps;
        public float ChainRange;
        public ZoneKind Zone;
        public float ZoneSeconds;
        public float ZoneDamagePerSecond;
        public float ZoneSpeedShare;
        public float ZoneStrikesPerSecond;
        public float ZoneStrikeDamage;
        public float FuseSeconds;
        public float RestSeconds;
        public int AroundArms;
        public float ArmShare;
        public bool IsLine;
        public float FloorShare;
        public RepeatSettings Repeat;
        public RoamSettings Roam;
    }
}
