using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Every red area and every arrow of the fight.</summary>
    public sealed class ThreatsView : MonoBehaviour
    {
        /// <summary>A hero this close to a red area touches its edge, metres.</summary>
        private const float EdgeMargin = 1.5f;

        /// <summary>One that lands this much sooner is an earlier one, seconds.</summary>
        private const float EarlierSeconds = 0.1f;

        /// <summary>Half the width of the narrowest warning, metres.</summary>
        private const float LookEvery = 0.5f;

        [SerializeField] private ThreatView threatPrefab;
        [SerializeField] private Transform arrowPrefab;
        [SerializeField, Min(1), Tooltip("With this many circles at once the red inside gets calmer.")]
        private int manyCircles = 4;
        [SerializeField, Range(0f, 1f), Tooltip("How much of the red inside is left then.")]
        private float calmStrength = 0.65f;
        [SerializeField, Range(0f, 1f), Tooltip("How strong the line of a warning begins while an earlier one still shows.")]
        private float laterStrength = 0.5f;
        [SerializeField, Range(0.01f, 1f), Tooltip("It has its full strength after this share of its time.")]
        private float laterShare = 0.4f;

        private Battle battle;
        private ThreatView[] threats;
        private Transform[] arrows;

        public void Init(Battle shownBattle)
        {
            battle = shownBattle;
            threats = new ThreatView[battle.Threats.Length];
            for (int i = 0; i < threats.Length; i++)
            {
                threats[i] = Instantiate(threatPrefab, transform);
            }
            arrows = new Transform[battle.Arrows.Length];
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i] = Instantiate(arrowPrefab, transform);
            }
        }

        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        public void Show(float blend)
        {
            float strength = CountCircles() >= manyCircles ? calmStrength : 1f;
            for (int i = 0; i < threats.Length; i++)
            {
                threats[i].Show(battle.Threats[i], strength, EdgeStrengthOf(battle.Threats[i]));
            }
            for (int i = 0; i < arrows.Length; i++)
            {
                ref readonly ArrowFlight arrow = ref battle.Arrows[i];
                arrows[i].gameObject.SetActive(arrow.IsActive);
                if (arrow.IsActive)
                {
                    arrows[i].localPosition = Vector2.Lerp(arrow.PreviousPosition, arrow.Position, blend);
                    arrows[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(arrow.Velocity.y, arrow.Velocity.x) * Mathf.Rad2Deg);
                }
            }
        }

        /// <summary>The edge of a red area runs over somebody who stands here.</summary>
        public bool Touches(Vector2 place)
        {
            foreach (Threat threat in battle.Threats)
            {
                bool isNear = threat.Shape == ThreatShape.Cone
                    ? (place - threat.Place).magnitude < threat.Reach + EdgeMargin
                    : threat.Covers(place, EdgeMargin);
                if (isNear && threat.IsActive && !threat.IsHarmless)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A red area can be seen somewhere in this part of the world.</summary>
        public bool LiesUnder(in Rect part)
        {
            WalkGrid grid = battle.Arena.Grid;
            foreach (Threat threat in battle.Threats)
            {
                if (!threat.IsActive || threat.IsHarmless)
                {
                    continue;
                }
                for (float x = part.xMin; x <= part.xMax; x += LookEvery)
                {
                    for (float y = part.yMin; y <= part.yMax; y += LookEvery)
                    {
                        var place = new Vector2(x, y);
                        if (threat.Covers(place, 0f) && (grid == null || !grid.StopsShots(place)))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private float EdgeStrengthOf(in Threat threat)
        {
            foreach (Threat other in battle.Threats)
            {
                if (other.IsActive && !other.IsHarmless && other.RemainingSeconds < threat.RemainingSeconds - EarlierSeconds)
                {
                    return Mathf.Lerp(laterStrength, 1f, threat.Share / laterShare);
                }
            }
            return 1f;
        }

        private int CountCircles()
        {
            int count = 0;
            foreach (Threat threat in battle.Threats)
            {
                count += threat.IsActive && !threat.IsHarmless && threat.Shape == ThreatShape.Circle ? 1 : 0;
            }
            return count;
        }
    }
}
