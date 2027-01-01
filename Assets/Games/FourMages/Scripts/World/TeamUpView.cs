using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The circle on the floor that everybody casts into: who is in, and how much time is left.</summary>
    public sealed class TeamUpView : MonoBehaviour
    {
        [SerializeField, Tooltip("The circle of runes.")]
        private SpriteRenderer seal;
        [SerializeField, Tooltip("Exactly how large the circle is.")]
        private CircleLine edge;
        [SerializeField, Tooltip("Becomes smaller while the time runs out.")]
        private CircleLine clock;
        [SerializeField, Tooltip("One per slot: what this one put in.")]
        private SpriteRenderer[] parts;
        [SerializeField, Range(0f, 1f)] private float sealStrength = 0.7f;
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
            Color tint = look.OfPlayer(teamUp.CallerSlot);
            edge.Show(teamUp.Place, teamUp.Radius, tint);
            clock.Show(teamUp.Place, teamUp.Radius * teamUp.RemainingShare, Color.white);
            seal.transform.localPosition = teamUp.Place;
            seal.sprite = look.SealOf(teamUp.Radius).At(1f - teamUp.RemainingShare);
            tint.a = sealStrength;
            seal.color = tint;
            for (int i = 0; i < parts.Length; i++)
            {
                ShowPart(teamUp, i);
            }
        }

        private void ShowPart(TeamUp teamUp, int slot)
        {
            parts[slot].enabled = teamUp.HasJoined(slot);
            if (!parts[slot].enabled)
            {
                return;
            }
            Element? element = teamUp.ElementOf(slot);
            Vector2 away = Quaternion.Euler(0f, 0f, 135f - slot * 90f) * Vector2.right;
            parts[slot].transform.localPosition = teamUp.Place + away * (teamUp.Radius * partDistance);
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
