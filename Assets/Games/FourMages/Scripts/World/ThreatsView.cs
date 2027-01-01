using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Every red area and every arrow of the fight.</summary>
    public sealed class ThreatsView : MonoBehaviour
    {
        [SerializeField] private ThreatView threatPrefab;
        [SerializeField] private Transform arrowPrefab;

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
            for (int i = 0; i < threats.Length; i++)
            {
                threats[i].Show(battle.Threats[i]);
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
    }
}
