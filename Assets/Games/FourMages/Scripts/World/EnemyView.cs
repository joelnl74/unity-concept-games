using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The picture of one skeleton or dummy, with the mark above it.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        private const float SmallestStep = 0.005f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField, Tooltip("Red, and only on while an attack is about to land.")]
        private GameObject warning;
        [SerializeField, Tooltip("Shrinks as the mark runs out.")]
        private Transform mark;
        [SerializeField, Tooltip("The shape and colour of the element.")]
        private SpriteRenderer markShape;
        [SerializeField, Tooltip("The colour of the mage who placed the mark.")]
        private SpriteRenderer markOwner;

        private LookConfig look;
        private Vector2 facing = Vector2.down;
        private float walkOffset;

        public void Init(LookConfig lookConfig, float clockOffset)
        {
            look = lookConfig;
            walkOffset = clockOffset;
        }

        /// <param name="markShare">How much of its time the mark has left, 0 to 1.</param>
        public void Show(in Enemy enemy, float blend, float markShare)
        {
            transform.localPosition = Vector2.Lerp(enemy.PreviousPosition, enemy.Position, blend);
            ShowBody(enemy);
            body.color = enemy.HurtSeconds > 0f ? look.Hurt : enemy.IsDummy ? look.Dummy : look.Skeleton;
            SetActive(warning, enemy.WarningSeconds > 0f);
            bool isMarked = enemy.Mark.IsActive;
            SetActive(mark.gameObject, isMarked);
            if (!isMarked)
            {
                return;
            }
            mark.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, markShare);
            markShape.sprite = look.ShapeOf(enemy.Mark.Element);
            markOwner.color = look.OfPlayer(enemy.Mark.OwnerSlot);
        }

        private void ShowBody(in Enemy enemy)
        {
            if (enemy.IsDummy)
            {
                body.sprite = look.DummySprite;
                return;
            }
            Vector2 step = enemy.Position - enemy.PreviousPosition;
            bool isWalking = step.sqrMagnitude > SmallestStep * SmallestStep;
            // A skeleton that is pushed back keeps looking where it was going
            if (isWalking && enemy.PushVelocity.sqrMagnitude < 1f)
            {
                facing = step;
            }
            body.sprite = look.SkeletonSheet.Pick(facing, isWalking, Time.time + walkOffset);
        }

        private static void SetActive(GameObject part, bool isOn)
        {
            if (part.activeSelf != isOn)
            {
                part.SetActive(isOn);
            }
        }
    }
}
