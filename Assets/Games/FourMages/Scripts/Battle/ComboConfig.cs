using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The hook of the game: how long a mark waits, and what finishing a friend's mark is worth.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Combos", fileName = "ComboConfig")]
    public sealed class ComboConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f), Tooltip("How long a mark stays on an enemy, seconds.")]
        private float markSeconds = 5f;
        [SerializeField, Min(1f), Tooltip("How many times stronger a combo is when two different mages made it.")]
        private float partyPower = 2f;
        [SerializeField, Min(1f), Tooltip("How many times larger that combo is.")]
        private float partySizeShare = 1.3f;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public ComboSettings ToSettings()
        {
            return new ComboSettings
            {
                MarkSeconds = markSeconds,
                PartyPower = partyPower,
                PartySizeShare = partySizeShare
            };
        }
    }
}
