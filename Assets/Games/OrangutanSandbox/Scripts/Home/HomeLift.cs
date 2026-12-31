using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The luggage lift: up, a while at the top, down, a while at the bottom, for ever. It goes by the world clock alone, so in a
    /// shared town it is in the same place in both windows without a word about it. Whoever is under it is let through and never
    /// pressed into the ground.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HomeLift : MonoBehaviour
    {
        [SerializeField, Tooltip("What one stands on. Its top is at the height of this object.")]
        private Collider floor;
        [SerializeField, Tooltip("From the beam down to the lift. Drawn one metre long; it is stretched.")]
        private Transform rope;
        [SerializeField, Min(0.5f), Tooltip("From the bottom, where it stands in the prefab, to the top, metres.")]
        private float height = 5.2f;
        [SerializeField, Min(0.5f), Tooltip("Seconds for one way.")]
        private float rideTime = 5f;
        [SerializeField, Min(0f), Tooltip("Seconds it waits at each end.")]
        private float waitTime = 3f;
        [SerializeField, Min(0.1f), Tooltip("Half the size of the floor, metres.")]
        private float halfSize = 0.7f;

        private Rigidbody body;
        private Vector3 bottom;
        private float ropeTop;

        public float Height => height;
        public float Period => 2f * (rideTime + waitTime);
        /// <summary>0 at the bottom, 1 at the top.</summary>
        public float Share { get; private set; }

        /// <summary>Where it is at that time, 0 to 1.</summary>
        public float ShareAt(float time)
        {
            float at = Mathf.Repeat(time, Period);
            float up = Mathf.Clamp01((at - waitTime) / rideTime);
            float down = Mathf.Clamp01((at - 2f * waitTime - rideTime) / rideTime);
            return Mathf.SmoothStep(0f, 1f, up) - Mathf.SmoothStep(0f, 1f, down);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            bottom = transform.position;
            ropeTop = rope.position.y;
        }

        private void OnEnable()
        {
            Share = ShareAt(WorldClock.Now);
            body.position = transform.position = Place;
        }

        private void FixedUpdate()
        {
            Share = ShareAt(WorldClock.Now);
            body.MovePosition(Place);
            floor.enabled = !IsSomebodyBelow();
        }

        private void LateUpdate()
        {
            rope.position = new Vector3(rope.position.x, ropeTop, rope.position.z);
            rope.localScale = new Vector3(1f, Mathf.Max(0.1f, ropeTop - transform.position.y), 1f);
        }

        private Vector3 Place => bottom + Vector3.up * (height * Share);

        private bool IsSomebodyBelow()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null)
            {
                return false;
            }
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                Vector3 local = transform.InverseTransformPoint(game.Everyone[i].transform.position);
                if (Mathf.Abs(local.x) < halfSize + 0.3f && Mathf.Abs(local.z) < halfSize + 0.3f && local.y < -0.4f && local.y > -height - 1f)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.8f);
            Vector3 from = Application.isPlaying ? bottom : transform.position;
            Gizmos.DrawLine(from, from + Vector3.up * height);
            Gizmos.DrawWireCube(from + Vector3.up * height, new Vector3(halfSize * 2f, 0.1f, halfSize * 2f));
        }
    }
}
