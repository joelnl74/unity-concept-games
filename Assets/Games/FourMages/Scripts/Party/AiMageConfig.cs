using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// How the friends of the computer play. They use the same controls as a player, so these are human limits:
    /// how fast they type, how well they aim, how quickly they answer you and how much room they leave you. Typing and
    /// moving are the same for every class.
    /// </summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/AI Mage", fileName = "AiMageConfig")]
    public sealed class AiMageConfig : ScriptableObject
    {
        private const int ElementCount = 4;

        [SerializeField, Tooltip("The element each AI mage opens with in the first wave, in the order of their places.")]
        private Element[] favourites = { Element.Fire, Element.Water, Element.Earth };
        [SerializeField, Tooltip("On: every wave they move on to the next element, so the one that is left for you changes too.")]
        private bool changesEveryWave = true;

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

        [Header("Playing together with you")]
        [SerializeField, Min(0f), Tooltip("How long your mark stands before the nearest friend starts to finish it, seconds.")]
        private float answerSeconds = 0.5f;
        [SerializeField, Min(0f), Tooltip("They finish a mark of another AI mage only when it has less than this left, seconds. Before that it is yours.")]
        private float stepInSeconds = 1.4f;
        [SerializeField, Min(0.1f), Tooltip("They prefer targets this close to where you aim, metres.")]
        private float focusMetres = 6f;
        [SerializeField, Min(0f), Tooltip("How much they prefer them. 4 counts as four extra enemies. 0: they do not look at your aim.")]
        private float focusWeight = 5f;
        [SerializeField, Min(1), Tooltip("From this many enemies together they type their element twice.")]
        private int bigSpellCrowd = 5;
        [SerializeField, Min(1), Tooltip("From this many enemies together they type their element three times.")]
        private int hugeSpellCrowd = 11;
        [SerializeField, Min(1), Tooltip("The boss counts as this many enemies together.")]
        private int bossWorth = 7;
        [SerializeField, Min(1f), Tooltip("Farthest target they pick, metres.")]
        private float castRange = 10f;
        [SerializeField, Min(0f), Tooltip("A mark of their own with more time left than this does not need renewing, seconds.")]
        private float freshMarkSeconds = 2f;
        [SerializeField, Min(0f), Tooltip("Two friends aim at the same crowd when their aims are this close, metres.")]
        private float sameTargetMetres = 2.5f;
        [SerializeField, Range(0f, 1f), Tooltip("How much a crowd is still worth when another friend already aims at it.")]
        private float sameTargetShare = 0.25f;

        [Header("Moving")]
        [SerializeField, Min(0f), Tooltip("How far from you they like to stand, metres.")]
        private float formationDistance = 5f;
        [SerializeField, Min(0.1f), Tooltip("They keep at least this far from each other, metres.")]
        private float friendRoom = 3.5f;
        [SerializeField, Min(0.1f), Tooltip("They keep at least this far from you, metres.")]
        private float playerRoom = 3f;
        [SerializeField, Min(0f), Tooltip("They step out of the line between you and where you aim. Half the width of that line, metres.")]
        private float aimLineRoom = 1.3f;
        [SerializeField, Min(0.1f), Tooltip("They keep at least this far from a wall, metres.")]
        private float wallRoom = 4f;
        [SerializeField, Min(0.1f), Tooltip("They walk away from enemies closer than this, metres.")]
        private float fleeDistance = 3.5f;
        [SerializeField, Min(1), Tooltip("They dodge when this many enemies stand right beside them.")]
        private int dodgeCrowd = 3;
        [SerializeField, Min(0f), Tooltip("An enemy counts as right beside them when its body is this close, metres.")]
        private float dodgeReach = 1.02f;
        [SerializeField, Min(0.1f), Tooltip("They judge the place this far ahead in every direction, metres.")]
        private float lookAheadMetres = 1.6f;
        [SerializeField, Min(0.02f), Tooltip("How often they choose a new direction, seconds.")]
        private float decideSeconds = 0.12f;
        [SerializeField, Min(0f), Tooltip("How much they mind enemies close by, compared with the other weights.")]
        private float dangerWeight = 3f;
        [SerializeField, Min(0f), Tooltip("How much they mind standing behind the boss, where nobody sees them.")]
        private float behindBossWeight = 5f;
        [SerializeField, Tooltip("How far the boss hides the floor: to each side, and up from its feet, metres.")]
        private Vector2 behindBossRoom = new Vector2(2.6f, 5.5f);
        [SerializeField, Min(0f), Tooltip("They step this far out of a red area, metres.")]
        private float threatRoom = 0.7f;
        [SerializeField, Min(0f), Tooltip("How much they mind standing in a red area.")]
        private float threatWeight = 9f;
        [SerializeField, Min(0f), Tooltip("How long a red area shows before they see it, seconds.")]
        private float threatNoticeSeconds = 0.3f;
        [SerializeField, Min(0f), Tooltip("How much they mind a wall close by.")]
        private float wallWeight = 4f;
        [SerializeField, Min(0f), Tooltip("How much they mind standing close to you or another friend.")]
        private float roomWeight = 3f;
        [SerializeField, Min(0f), Tooltip("How much they mind standing in your line of fire.")]
        private float aimLineWeight = 1.5f;
        [SerializeField, Min(0f), Tooltip("How much they want to be at their own side of you, for every metre away from it.")]
        private float placeWeight = 0.12f;
        [SerializeField, Min(0f), Tooltip("They stay this close to a fallen friend while they help, metres. Less than the revive range of the mages.")]
        private float reviveReach = 1.2f;
        [SerializeField, Min(0f), Tooltip("How much they mind leaving it, for every metre. Less than a red area, so that they step out of one.")]
        private float reviveWeight = 6f;

        /// <param name="waveNumber">From 1. 0 is the practice.</param>
        public Element FavouriteOf(int aiIndex, int waveNumber)
        {
            int moved = changesEveryWave ? Mathf.Max(0, waveNumber - 1) : 0;
            return (Element)(((int)favourites[aiIndex % favourites.Length] + moved) % ElementCount);
        }

        [Header("Charging the weapon of a warrior")]
        [SerializeField, Min(0f), Tooltip("From one of these spells to the next, for all AI mages together, seconds.")]
        private float helpWaitSeconds = 6f;
        [SerializeField, Min(0f), Tooltip("How far the warrior may be, metres.")]
        private float helpDistance = 9f;
        [SerializeField, Min(0f), Tooltip("Only while an enemy is this close to the warrior, metres.")]
        private float helpEnemyDistance = 3f;
        [SerializeField, Min(0f), Tooltip("How far behind the warrior the spell lands, metres.")]
        private float helpBehind = 1.5f;
        [SerializeField, Range(1, 3), Tooltip("How often the element is typed.")]
        private int helpRunes = 2;

        [Header("A strong spell on what lies on the floor, after a player has shown it")]
        [SerializeField, Min(1), Tooltip("Only with this many enemies in it.")]
        private int reactionCrowd = 4;
        [SerializeField, Min(0f), Tooltip("Only when it stays at least this long, seconds.")]
        private float reactionSeconds = 1.5f;

        [Header("Playing a warrior")]
        [SerializeField]
        private AiWarriorSettings warrior = new AiWarriorSettings
        {
            reach = 7f, leash = 8f, stragglers = 3, gap = 0.9f, strike = 1.9f, chainReach = 5.5f, crowd = 4,
            restSecondsMin = 1f, restSecondsMax = 1.8f, carefulHealthShare = 0.3f,
            protectMetres = 2.5f, protectWeight = 4f, comboWeight = 3f, stickWeight = 1f,
            guardWaitSeconds = 4f, guardCrowd = 2, guardMetres = 2.5f
        };

        /// <summary>A plain copy for the brain, so that a fight never touches the asset.</summary>
        public AiMageSettings ToSettings()
        {
            return new AiMageSettings
            {
                HelpWaitSeconds = helpWaitSeconds,
                HelpDistance = helpDistance,
                HelpEnemyDistance = helpEnemyDistance,
                HelpBehind = helpBehind,
                HelpRunes = helpRunes,
                ReactionCrowd = reactionCrowd,
                ReactionSeconds = reactionSeconds,
                Warrior = warrior,
                TypeSecondsMin = typeSecondsMin,
                TypeSecondsMax = typeSecondsMax,
                RestSecondsMin = restSecondsMin,
                RestSecondsMax = restSecondsMax,
                AimError = aimError,
                AnswerSeconds = answerSeconds,
                StepInSeconds = stepInSeconds,
                FocusMetres = focusMetres,
                FocusWeight = focusWeight,
                BigSpellCrowd = bigSpellCrowd,
                HugeSpellCrowd = hugeSpellCrowd,
                CastRange = castRange,
                FormationDistance = formationDistance,
                FriendRoom = friendRoom,
                PlayerRoom = playerRoom,
                AimLineRoom = aimLineRoom,
                WallRoom = wallRoom,
                FleeDistance = fleeDistance,
                DodgeCrowd = dodgeCrowd,
                DodgeReach = dodgeReach,
                LookAheadMetres = lookAheadMetres,
                DecideSeconds = decideSeconds,
                DangerWeight = dangerWeight,
                BehindBossWeight = behindBossWeight,
                BehindBossRoom = behindBossRoom,
                ThreatRoom = threatRoom,
                ThreatWeight = threatWeight,
                ThreatNoticeSeconds = threatNoticeSeconds,
                BossWorth = bossWorth,
                WallWeight = wallWeight,
                RoomWeight = roomWeight,
                AimLineWeight = aimLineWeight,
                PlaceWeight = placeWeight,
                ReviveReach = reviveReach,
                ReviveWeight = reviveWeight,
                FreshMarkSeconds = freshMarkSeconds,
                SameTargetMetres = sameTargetMetres,
                SameTargetShare = sameTargetShare
            };
        }
    }
}
