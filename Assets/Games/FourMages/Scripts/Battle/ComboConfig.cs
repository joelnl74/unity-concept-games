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
        [SerializeField, Range(0.1f, 1f), Tooltip("What a mixed spell is worth when one mage makes all of it alone, as a share of its damage. Low makes teamwork matter.")]
        private float alonePower = 0.55f;

        [Header("A mixed pair with one element doubled")]
        [SerializeField, Min(1f), Tooltip("How many times stronger.")]
        private float chargedPower = 1.5f;
        [SerializeField, Min(1f), Tooltip("How many times larger.")]
        private float chargedSizeShare = 1.2f;

        [Header("Many marks in one hit")]
        [SerializeField, Min(0f), Tooltip("Extra strength and size for every further mark of a friend that is used up, as a share.")]
        private float powerPerExtraMark = 0.1f;
        [SerializeField, Min(0f), Tooltip("The most that all extra marks together can add, as a share.")]
        private float largestMarkBonus = 0.5f;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public ComboSettings ToSettings()
        {
            return new ComboSettings
            {
                MarkSeconds = markSeconds,
                PartyPower = partyPower,
                PartySizeShare = partySizeShare,
                AlonePower = alonePower,
                ChargedPower = chargedPower,
                ChargedSizeShare = chargedSizeShare,
                PowerPerExtraMark = powerPerExtraMark,
                LargestMarkBonus = largestMarkBonus
            };
        }
    }
}
