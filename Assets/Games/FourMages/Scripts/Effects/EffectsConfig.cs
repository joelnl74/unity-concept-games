using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How many particles, how much light and how much camera shake every event of the fight gives.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Effects", fileName = "EffectsConfig")]
    public sealed class EffectsConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Fire, Water, Storm, Earth.")]
        private ElementEffects[] elements;
        [SerializeField, Tooltip("Steam, Magma, Mud, Storm, Boil.")]
        private ZoneEffects[] zones;
        [SerializeField, Tooltip("The spells that players have to find themselves.")]
        private SecretLooks secrets;

        [Header("Party combo, in the colours of both mages")]
        [SerializeField, Range(0f, 1f), Tooltip("Share of the sparks of a hit on the boss, so that you still see what it is about to do.")]
        private float overBossShare = 0.4f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the sparks of every landing. Fewer keep the fight readable.")]
        private float landingShare = 0.3f;
        [SerializeField] private ParticlePuff comboBurst;
        [SerializeField, Min(0.1f), Tooltip("Sparkles on the line from both mages, per metre.")]
        private float comboSparklesPerMetre = 3f;
        [SerializeField] private LightFlash comboFlash;

        [Header("Skeletons")]
        [SerializeField, Tooltip("When one falls apart.")]
        private ParticlePuff[] death;

        [Header("Mages")]
        [SerializeField, Tooltip("Dust from the feet.")]
        private ParticlePuff step;
        [SerializeField, Min(0f), Tooltip("Puffs of dust per second while walking.")]
        private float stepsPerSecond = 5f;
        [SerializeField, Min(0f), Tooltip("Puffs of dust per second while dodging.")]
        private float dodgePuffsPerSecond = 45f;
        [SerializeField, Tooltip("Where a mage comes apart and where it comes together, in its colour.")]
        private ParticlePuff blink;
        [SerializeField, Tooltip("On its way between the two.")]
        private ParticlePuff blinkTrail;
        [SerializeField, Min(0f)] private float blinkTrailsPerSecond = 60f;
        [SerializeField, Tooltip("Its colour comes from the player.")]
        private LightFlash blinkFlash;
        [SerializeField] private ParticlePuff hurt;
        [SerializeField] private ParticlePuff fallen;
        [SerializeField] private ParticlePuff revived;
        [SerializeField] private LightFlash revivedFlash;
        [SerializeField, Tooltip("Around every mage when the fight is won.")]
        private ParticlePuff won;
        [SerializeField] private Color gold = new Color(1f, 0.84f, 0.4f);

        [Header("Calm")]
        [SerializeField, Range(0f, 1f), Tooltip("How many of their particles your friends show beside your own.")]
        private float friendsShare = 0.5f;
        [SerializeField, Min(0f), Tooltip("Camera shake of your own spell, metres for every metre of its size. 0 turns all shaking off.")]
        private float shakePerMetre = 0.05f;
        [SerializeField, Min(0f), Tooltip("Camera shake when your mage is hit, metres.")]
        private float hurtShake = 0.25f;
        [SerializeField, Min(0f), Tooltip("Camera shake when gates shut, metres.")]
        private float gateShake = 0.3f;

        public float OverBossShare => overBossShare;
        public float LandingShare => landingShare;
        public ParticlePuff ComboBurst => comboBurst;
        public float ComboSparklesPerMetre => comboSparklesPerMetre;
        public LightFlash ComboFlash => comboFlash;
        public ParticlePuff[] Death => death;
        public ParticlePuff Step => step;
        public float StepsPerSecond => stepsPerSecond;
        public float DodgePuffsPerSecond => dodgePuffsPerSecond;
        public ParticlePuff Blink => blink;
        public ParticlePuff BlinkTrail => blinkTrail;
        public float BlinkTrailsPerSecond => blinkTrailsPerSecond;
        public LightFlash BlinkFlash => blinkFlash;
        public ParticlePuff Hurt => hurt;
        public ParticlePuff Fallen => fallen;
        public ParticlePuff Revived => revived;
        public LightFlash RevivedFlash => revivedFlash;
        public ParticlePuff Won => won;
        public Color Gold => gold;
        public float FriendsShare => friendsShare;
        public float ShakePerMetre => shakePerMetre;
        public float HurtShake => shakePerMetre > 0f ? hurtShake : 0f;
        public float GateShake => shakePerMetre > 0f ? gateShake : 0f;

        public ElementEffects Of(Element element) => elements[(int)element];

        public ZoneEffects Of(ZoneKind zone) => SecretLooks.Has(zone) ? secrets.Of(zone).Effects : zones[(int)zone - 1];
    }
}
