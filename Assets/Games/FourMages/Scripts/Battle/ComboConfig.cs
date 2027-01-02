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

        [Header("Secret spells: one element around another, or a strong element onto what lies on the floor")]
        [SerializeField, Min(0.1f), Tooltip("What a secret spell is worth when one mage makes all of it alone, as a share of its damage. 1: who knows it needs nobody.")]
        private float secretPower = 1f;
        [SerializeField, Min(1f), Tooltip("How many times stronger the floor makes it when a friend put down what lay there.")]
        private float secretFriendPower = 1.5f;

        [Header("Many marks in one hit")]
        [SerializeField, Min(0f), Tooltip("Extra strength and size for every further mark of a friend that is used up, as a share.")]
        private float powerPerExtraMark = 0.1f;
        [SerializeField, Min(0f), Tooltip("The most that all extra marks together can add, as a share.")]
        private float largestMarkBonus = 0.5f;

        [Header("Team-up: one big spell of the whole party")]
        [SerializeField, Min(0), Tooltip("How many combos with a friend fill the meter. 0: there is no team-up.")]
        private int teamUpSteps = 12;
        [SerializeField, Min(0.5f), Tooltip("Size of the circle that everybody casts into, metres.")]
        private float teamUpRadius = 3.5f;
        [SerializeField, Min(1f), Tooltip("How far away the circle can be put down, metres.")]
        private float teamUpRange = 9f;
        [SerializeField, Min(0.5f), Tooltip("How long everybody has to join, seconds.")]
        private float teamUpJoinSeconds = 4f;
        [SerializeField, Min(1f), Tooltip("How many times stronger than a combo with a friend.")]
        private float teamUpPower = 3f;
        [SerializeField, Min(1f), Tooltip("How many times larger than a combo with a friend.")]
        private float teamUpSizeShare = 2f;
        [SerializeField, Min(1f), Tooltip("How many times larger again for a warrior who joins without magic in the weapon.")]
        private float teamUpWarriorSizeShare = 1.25f;
        [SerializeField, Min(0f), Tooltip("How long the fight is slow when the spell comes, seconds.")]
        private float teamUpSlowSeconds = 0.5f;
        [SerializeField, Range(0.1f, 1f), Tooltip("How fast the fight goes then. 1 is normal.")]
        private float teamUpSlowSpeed = 0.35f;
        [SerializeField, Min(0f), Tooltip("AI friends join after this long, seconds.")]
        private float teamUpAiWaitSeconds = 1f;
        [SerializeField, Min(0f), Tooltip("With so much time left they stop keeping room for players, seconds.")]
        private float teamUpAiLastSeconds = 1.2f;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public ComboSettings ToSettings()
        {
            return new ComboSettings
            {
                MarkSeconds = markSeconds,
                PartyPower = partyPower,
                PartySizeShare = partySizeShare,
                AlonePower = alonePower,
                SecretPower = secretPower,
                SecretFriendPower = secretFriendPower,
                ChargedPower = chargedPower,
                ChargedSizeShare = chargedSizeShare,
                PowerPerExtraMark = powerPerExtraMark,
                LargestMarkBonus = largestMarkBonus,
                TeamUp = new TeamUpSettings
                {
                    Steps = teamUpSteps,
                    Radius = teamUpRadius,
                    Range = teamUpRange,
                    JoinSeconds = teamUpJoinSeconds,
                    Power = teamUpPower,
                    SizeShare = teamUpSizeShare,
                    WarriorSizeShare = teamUpWarriorSizeShare,
                    SlowSeconds = teamUpSlowSeconds,
                    SlowSpeed = teamUpSlowSpeed,
                    AiWaitSeconds = teamUpAiWaitSeconds,
                    AiLastSeconds = teamUpAiLastSeconds
                }
            };
        }
    }
}
