using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A short touch at the brim after putting something on. It borrows a hand that nothing else needs, and gives it back at
    /// once when the player does anything or the body leaves the ground. Only for the eye.
    /// </summary>
    [DefaultExecutionOrder(10)]     // after the orangutan has moved
    public sealed class HatTip : MonoBehaviour
    {
        [SerializeField] private OrangutanController ape;
        [SerializeField] private CosmeticWearer wearer;
        [SerializeField, Range(0.1f, 1f), Tooltip("Time for the hand to get there, seconds.")]
        private float reach = 0.34f;
        [SerializeField, Range(0f, 3f), Tooltip("Time it stays there, seconds.")]
        private float hold = 0.75f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Time to let go, seconds.")]
        private float letGo = 0.3f;
        [SerializeField, Range(0.1f, 5f), Tooltip("If there is no quiet moment within this time it does not happen, seconds.")]
        private float patience = 1.5f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Slower than this counts as standing, m/s.")]
        private float standing = 0.25f;

        private bool isWanted;
        private float wantedUntil, endsAt;
        private Limb hand;

        public bool IsTipping { get; private set; }

        /// <summary>At the next quiet moment.</summary>
        public void Ask()
        {
            isWanted = true;
            wantedUntil = -1f;      // counts from when the game goes on
        }

        public void Cancel()
        {
            isWanted = false;
            if (IsTipping)
            {
                IsTipping = false;
                wearer.Pose.Release(hand, letGo);
            }
        }

        private void OnDisable() => Cancel();

        private void Update()
        {
            if (!isWanted && !IsTipping || Time.deltaTime <= 0f)
            {
                return;
            }
            if (IsTipping)
            {
                if (Time.time >= endsAt || !IsQuiet() || wearer.At(CosmeticSlot.Head) == null)
                {
                    Cancel();
                }
                return;
            }
            if (wantedUntil < 0f)
            {
                wantedUntil = Time.time + patience;
            }
            if (Time.time > wantedUntil)
            {
                isWanted = false;
            }
            else if (IsQuiet())
            {
                Begin();
            }
        }

        private bool IsQuiet()
        {
            return ape.State == ApeState.Ground && ape.Carried == null && ape.MoveInput.sqrMagnitude < 0.01f && ape.Velocity.sqrMagnitude < standing * standing;
        }

        private void Begin()
        {
            isWanted = false;
            WornCosmetic worn = wearer.At(CosmeticSlot.Head);
            if (worn == null || !worn.Item.CanBeTipped)
            {
                return;
            }
            hand = Limb.HandR;
            Vector3 at = worn.Item.TipPoint;
            Transform hat = worn.Visual;
            wearer.Pose.Plant(hand, new ContactTarget
            {
                Support = hat,
                Point = hat.TransformPoint(at),
                Normal = hat.TransformDirection(new Vector3(0.9f, 0.3f, 0.3f)).normalized,
                Direction = hat.TransformDirection(new Vector3(-0.35f, 0.1f, 1f)).normalized,     // along the edge of the brim
                Hint = new Vector3(1f, -0.7f, 0.2f),        // elbow out and down, so that the arm does not cover the face
                Use = HandUse.Grip,
            }, reach);
            IsTipping = true;
            endsAt = Time.time + reach + hold;
        }
    }
}
