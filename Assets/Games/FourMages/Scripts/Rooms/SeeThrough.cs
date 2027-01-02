using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something tall on the floor. It turns faint while a mage stands behind it, so that nobody gets lost.
    /// In a room with a fight around it, it does so for enemies and red warnings too.</summary>
    public sealed class SeeThrough : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Range(0f, 1f)] private float faintStrength = 0.4f;
        [SerializeField, Min(0.1f), Tooltip("From full to faint, seconds.")]
        private float fadeSeconds = 0.15f;
        [SerializeField, Tooltip("Also while an enemy, the boss or a red warning is behind it.")]
        private bool showsFightBehind;

        private float strength = 1f;

        /// <summary>How tall it is above the place where it stands, metres.</summary>
        private float Height => picture.bounds.max.y - transform.position.y;

        public void Show(Battle battle, ThreatsView threats, float deltaSeconds)
        {
            bool isNeeded = IsSomebodyBehind(battle.Mages) || (showsFightBehind && IsFightBehind(battle, threats));
            float wanted = isNeeded ? faintStrength : 1f;
            strength = Mathf.MoveTowards(strength, wanted, deltaSeconds / fadeSeconds);
            picture.color = new Color(1f, 1f, 1f, strength);
        }

        private bool IsFightBehind(Battle battle, ThreatsView threats)
        {
            Bounds seen = picture.bounds;
            var part = new Rect(seen.min.x, transform.position.y, seen.size.x, Height);
            return Coverage.HasEnemyBehind(battle, part) || threats.LiesUnder(part);
        }

        private bool IsSomebodyBehind(Mage[] mages)
        {
            Vector2 foot = transform.position;
            float halfWidth = picture.bounds.extents.x;
            foreach (Mage mage in mages)
            {
                Vector2 apart = mage.Position - foot;
                if (apart.y > 0f && apart.y < Height && Mathf.Abs(apart.x) < halfWidth)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
