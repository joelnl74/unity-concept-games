using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something tall on the floor. It turns faint while a mage stands behind it, so that nobody gets lost.</summary>
    public sealed class SeeThrough : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Range(0f, 1f)] private float faintStrength = 0.4f;
        [SerializeField, Min(0.1f), Tooltip("From full to faint, seconds.")]
        private float fadeSeconds = 0.15f;

        private float strength = 1f;

        /// <summary>How tall it is above the place where it stands, metres.</summary>
        private float Height => picture.bounds.max.y - transform.position.y;

        public void Show(Mage[] mages, float deltaSeconds)
        {
            float wanted = IsSomebodyBehind(mages) ? faintStrength : 1f;
            strength = Mathf.MoveTowards(strength, wanted, deltaSeconds / fadeSeconds);
            picture.color = new Color(1f, 1f, 1f, strength);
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
