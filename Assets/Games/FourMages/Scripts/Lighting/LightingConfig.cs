using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How the whole courtyard answers to big spells, open gates and mages who appear.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Lighting", fileName = "LightingConfig")]
    public sealed class LightingConfig : ScriptableObject
    {
        [Header("The light over everything")]
        [SerializeField, Tooltip("Keep it violet.")]
        private Color moonColour = new Color(0.663f, 0.651f, 0.878f);
        [SerializeField, Min(0f), Tooltip("It decides how bright the open floor is. In a dungeon about 55 of 255, measured with Brightness.cs.")]
        private float moonStrength = 1.05f;

        [Header("Big spells dim the moon")]
        [SerializeField, Min(0f), Tooltip("Spells at least this large do it, metres.")]
        private float smallestRadius = 2.4f;
        [SerializeField, Range(0f, 1f), Tooltip("How much moonlight goes away. 0 turns it off.")]
        private float darkness = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("How much of that a spell of a friend does.")]
        private float friendsShare = 0.5f;
        [SerializeField, Min(0.01f)] private float fallSeconds = 0.06f;
        [SerializeField, Min(0f)] private float holdSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float riseSeconds = 0.6f;
        [SerializeField, Min(0.5f), Tooltip("The shortest time between two of them. Keeps the picture from flickering.")]
        private float restSeconds = 1.6f;
        [SerializeField, Tooltip("The light of the spell over a large part of the courtyard, in the colour of the spell.")]
        private LightFlash wash;
        [SerializeField, Range(0f, 1f), Tooltip("How much of that light a big spell gives when the moon is still resting.")]
        private float repeatShare = 0.35f;
        [SerializeField, Range(0f, 1f), Tooltip("The same for a secret spell. Their fire colours the whole room, and red warnings are hard to see in that.")]
        private float secretShare = 0.5f;

        [Header("Shadows that spells throw")]
        [SerializeField] private Color shadowColour = new Color(0.03f, 0.02f, 0.08f);
        [SerializeField, Range(0f, 1f), Tooltip("0 turns them off.")]
        private float shadowStrength = 0.8f;
        [SerializeField, Min(0.1f), Tooltip("Length beside the light, as a share of the figure.")]
        private float shortestShadow = 0.9f;
        [SerializeField, Min(0.1f), Tooltip("Length where the light ends.")]
        private float longestShadow = 2.6f;
        [SerializeField, Min(0.1f), Tooltip("No shadow is longer than this, metres. That of the boss would look like a hole in the floor.")]
        private float longestMetres = 2.4f;
        [SerializeField, Min(0f), Tooltip("How far a spell in the air throws them, metres.")]
        private float flightReach = 5f;

        [Header("Gates")]
        [SerializeField, Min(0f), Tooltip("An enemy this close to a gate when it appears lights it, metres.")]
        private float gateReach = 5f;
        [SerializeField, Min(0f)] private float gateStrength = 2.4f;
        [SerializeField, Min(0.1f), Tooltip("Seconds until the gate is dark after the last enemy.")]
        private float gateSeconds = 1.6f;
        [SerializeField, Range(0f, 1f), Tooltip("How bright a gate is before the wave, so that you know where it will come from.")]
        private float announceShare = 0.8f;
        [SerializeField, Min(0f), Tooltip("How often that light swells per second.")]
        private float announcePulse = 0.8f;

        [Header("Mages appear")]
        [SerializeField, Min(0.1f), Tooltip("Seconds until the moon is fully up at the start.")]
        private float openingSeconds = 2f;
        [SerializeField, Min(0f), Tooltip("Seconds between two mages.")]
        private float mageSeconds = 0.3f;
        [SerializeField, Tooltip("In the colour of the mage, also when a mage gets up again.")]
        private LightFlash mageFlash;
        [SerializeField, Min(0.1f)] private float pillarSeconds = 0.9f;

        public Color MoonColour => moonColour;
        public float MoonStrength => moonStrength;
        public float SmallestRadius => smallestRadius;
        public float Darkness => darkness;
        public float FriendsShare => friendsShare;
        public float FallSeconds => fallSeconds;
        public float HoldSeconds => holdSeconds;
        public float RiseSeconds => riseSeconds;
        public float RestSeconds => restSeconds;
        public LightFlash Wash => wash;
        public float RepeatShare => repeatShare;
        public float SecretShare => secretShare;
        public Color ShadowColour => shadowColour;
        public float ShadowStrength => shadowStrength;
        public float ShortestShadow => shortestShadow;
        public float LongestShadow => longestShadow;
        public float LongestMetres => longestMetres;
        public float FlightReach => flightReach;
        public float GateReach => gateReach;
        public float GateStrength => gateStrength;
        public float GateSeconds => gateSeconds;
        public float AnnounceShare => announceShare;
        public float AnnouncePulse => announcePulse;
        public float OpeningSeconds => openingSeconds;
        public float MageSeconds => mageSeconds;
        public LightFlash MageFlash => mageFlash;
        public float PillarSeconds => pillarSeconds;
    }
}
