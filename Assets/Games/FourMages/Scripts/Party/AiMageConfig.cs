using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// How the three AI mages play. They use the same controls as a player, so these are human limits:
    /// how fast they type, how well they aim and how long they leave a mark to you.
    /// </summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/AI Mage", fileName = "AiMageConfig")]
    public sealed class AiMageConfig : ScriptableObject
    {
        [SerializeField, Tooltip("The element each AI mage likes best, in the order of their places. Storm is left for the player.")]
        private Element[] favourites = { Element.Fire, Element.Water, Element.Earth };

        [Header("Typing at human speed")]
        [SerializeField, Min(0.05f), Tooltip("Shortest time for one key press, seconds.")]
        private float typeSecondsMin = 0.25f;
        [SerializeField, Min(0.05f), Tooltip("Longest time for one key press, seconds.")]
        private float typeSecondsMax = 0.45f;
        [SerializeField, Min(0f), Tooltip("Shortest rest after a cast, seconds.")]
        private float restSecondsMin = 0.7f;
        [SerializeField, Min(0f), Tooltip("Longest rest after a cast, seconds.")]
        private float restSecondsMax = 1.3f;
        [SerializeField, Min(0f), Tooltip("How far an aimed spell can land from its target, metres.")]
        private float aimError = 0.35f;

        [Header("Setting up for you")]
        [SerializeField, Min(0f), Tooltip("They finish a friend's mark only when it has less than this left, seconds. Before that it is yours.")]
        private float stepInSeconds = 1.4f;
        [SerializeField, Min(1), Tooltip("From this many enemies together they type their element twice.")]
        private int bigSpellCrowd = 5;
        [SerializeField, Min(1f), Tooltip("Farthest target they pick, metres.")]
        private float castRange = 10f;

        [Header("Moving")]
        [SerializeField, Min(0f), Tooltip("How far from you they like to stand, metres.")]
        private float formationDistance = 3.5f;
        [SerializeField, Min(0f), Tooltip("They walk away from enemies closer than this, metres.")]
        private float fleeDistance = 3f;
        [SerializeField, Min(1), Tooltip("They dodge when this many enemies stand right beside them.")]
        private int dodgeCrowd = 3;

        public Element FavouriteOf(int aiIndex) => favourites[aiIndex % favourites.Length];

        /// <summary>A plain copy for the brain, so that a fight never touches the asset.</summary>
        public AiMageSettings ToSettings()
        {
            return new AiMageSettings
            {
                TypeSecondsMin = typeSecondsMin,
                TypeSecondsMax = typeSecondsMax,
                RestSecondsMin = restSecondsMin,
                RestSecondsMax = restSecondsMax,
                StepInSeconds = stepInSeconds,
                AimError = aimError,
                BigSpellCrowd = bigSpellCrowd,
                CastRange = castRange,
                FormationDistance = formationDistance,
                FleeDistance = fleeDistance,
                DodgeCrowd = dodgeCrowd
            };
        }
    }
}
