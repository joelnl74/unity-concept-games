using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The circle on the floor that everybody casts into: who is in, and how much time is left.</summary>
    public sealed class TeamUpView : MonoBehaviour
    {
        [SerializeField, Tooltip("The empty circle of runes.")]
        private SpriteRenderer ring;
        [SerializeField, Tooltip("One per slot: lights up in the colour of whoever is in.")]
        private SpriteRenderer[] quarters;
        [SerializeField, Tooltip("Lights up when everybody is in.")]
        private SpriteRenderer heart;
        [SerializeField, Tooltip("Becomes smaller while the time runs out.")]
        private CircleLine clock;
        [SerializeField, Tooltip("One per slot: what this one put in.")]
        private SpriteRenderer[] parts;
        [SerializeField, Range(0f, 1f), Tooltip("How clearly the circle of the time shows.")]
        private float clockStrength = 0.7f;
        [SerializeField, Range(0f, 1f), Tooltip("Where the elements lie, as a share of the circle.")]
        private float partDistance = 0.55f;

        private Battle battle;
        private LookConfig look;

        public void Init(Battle shownBattle, LookConfig lookConfig)
        {
            battle = shownBattle;
            look = lookConfig;
            Hide();
        }

        public void Show()
        {
            TeamUp teamUp = battle.TeamUp;
            if (!teamUp.IsOpen)
            {
                Hide();
                return;
            }
            gameObject.SetActive(true);
            transform.localPosition = teamUp.Place;
            ring.color = look.OfPlayer(teamUp.CallerSlot);
            clock.Show(Vector2.zero, teamUp.Radius * teamUp.RemainingShare, new Color(1f, 1f, 1f, clockStrength));
            bool isComplete = true;
            for (int i = 0; i < parts.Length; i++)
            {
                ShowPart(teamUp, i);
                isComplete &= teamUp.HasJoined(i);
            }
            heart.enabled = isComplete;
        }

        private void ShowPart(TeamUp teamUp, int slot)
        {
            parts[slot].enabled = teamUp.HasJoined(slot);
            quarters[slot].enabled = parts[slot].enabled;
            quarters[slot].color = look.OfPlayer(slot);
            if (!parts[slot].enabled)
            {
                return;
            }
            Element? element = teamUp.ElementOf(slot);
            Vector2 away = Quaternion.Euler(0f, 0f, 45f - slot * 90f) * Vector2.right;
            parts[slot].transform.localPosition = away * (teamUp.Radius * partDistance);
            parts[slot].sprite = element.HasValue ? look.ShapeOf(element.Value) : look.Warrior.ShapeOf(WeaponKind.Shield);
        }

        private void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
