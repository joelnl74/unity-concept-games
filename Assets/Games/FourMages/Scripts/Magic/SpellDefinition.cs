using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One spell as a designer sees it: its name and its numbers.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Spell", fileName = "Spell")]
    public sealed class SpellDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Fixed text ID. Never change it once it is used in a save file.")]
        private string id;
        [SerializeField, Tooltip("What the player reads.")]
        private string displayName;
        [SerializeField] private SpellKind kind;

        [Header("Hit")]
        [SerializeField, Min(0f), Tooltip("Damage to everything it hits, points. For a chain: per jump.")]
        private float damage = 10f;
        [SerializeField, Min(0.1f), Tooltip("Size of the hit when cast forward, metres.")]
        private float radius = 1.2f;
        [SerializeField, Min(0.1f), Tooltip("Size of the hit when cast around yourself, metres.")]
        private float aroundRadius = 2.5f;
        [SerializeField, Range(-1f, 30f), Tooltip("Above 0: speed away from the middle, metres per second. Below 0: pulls, -1 is all the way to the middle.")]
        private float push = 4f;

        [Header("Flight")]
        [SerializeField, Min(1f), Tooltip("How far it can be cast, metres.")]
        private float range = 12f;
        [SerializeField, Min(1f), Tooltip("Flying speed, metres per second.")]
        private float flightSpeed = 22f;
        [SerializeField, Tooltip("On: lands where you aim. Off: bursts on the first enemy it touches.")]
        private bool fliesOver;

        [SerializeField, Min(0f), Tooltip("Time between the cast and the hit, seconds. Everybody sees the place meanwhile. 0: it flies there from the staff.")]
        private float fuseSeconds;

        [Header("Chain")]
        [SerializeField, Min(0), Tooltip("Enemies the lightning visits. 0: this spell is not a chain.")]
        private int chainJumps;
        [SerializeField, Min(0f), Tooltip("Longest jump, metres. Twice as far to a wet enemy.")]
        private float chainRange = 3f;

        [Header("What stays on the floor")]
        [SerializeField] private ZoneKind zone;
        [SerializeField, Min(0f), Tooltip("How long it stays, seconds.")]
        private float zoneSeconds = 4f;
        [SerializeField, Min(0f), Tooltip("Damage to enemies standing in it, points per second.")]
        private float zoneDamagePerSecond;
        [SerializeField, Range(0.05f, 1f), Tooltip("Share of their speed that enemies keep in it.")]
        private float zoneSpeedShare = 1f;
        [SerializeField, Min(0f), Tooltip("Lightning strikes per second on enemies standing in it.")]
        private float zoneStrikesPerSecond;
        [SerializeField, Min(0f), Tooltip("Damage of such a strike, points.")]
        private float zoneStrikeDamage;

        public string Id => id;
        public string DisplayName => displayName;
        public SpellKind Kind => kind;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public SpellSettings ToSettings()
        {
            return new SpellSettings
            {
                Kind = kind,
                Damage = damage,
                Radius = radius,
                AroundRadius = aroundRadius,
                Push = push,
                Range = range,
                FlightSpeed = flightSpeed,
                FliesOver = fliesOver,
                ChainJumps = chainJumps,
                ChainRange = chainRange,
                Zone = zone,
                ZoneSeconds = zoneSeconds,
                ZoneDamagePerSecond = zoneDamagePerSecond,
                ZoneSpeedShare = zoneSpeedShare,
                ZoneStrikesPerSecond = zoneStrikesPerSecond,
                ZoneStrikeDamage = zoneStrikeDamage,
                FuseSeconds = fuseSeconds
            };
        }
    }
}
