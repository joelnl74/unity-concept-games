using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Swings a shop door open for whoever comes near and shuts it behind them. This object is the hinge. The leaf is solid only
    /// while it is shut and nobody is near, so it keeps the camera and thrown things in the room, but never pushes or traps
    /// anybody. Each window of a shared town can do it by itself.
    /// </summary>
    public sealed class ShopDoor : MonoBehaviour
    {
        [SerializeField, Tooltip("Solid only while the door is shut.")]
        private Collider leaf;
        [SerializeField, Range(-150f, 150f), Tooltip("Open, degrees from shut.")]
        private float openAngle = -100f;
        [SerializeField, Min(0.5f), Tooltip("It opens when an orangutan is this close to the middle of the doorway, metres.")]
        private float openWithin = 2f;
        [SerializeField, Tooltip("Middle of the doorway, from the hinge.")]
        private Vector3 doorway = new Vector3(-0.6f, 1f, 0f);
        [SerializeField, Min(0.05f), Tooltip("Seconds it takes to swing.")]
        private float swingTime = 0.35f;

        private Quaternion shut;
        private Vector3 middle;
        private float share;

        /// <summary>0 is shut, 1 is open.</summary>
        public float Open => share;

        private void Awake()
        {
            shut = transform.localRotation;
            middle = transform.TransformPoint(doorway);
        }

        private void Update()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null)
            {
                return;
            }
            bool isWanted = false;
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                isWanted |= (game.Everyone[i].transform.position + Vector3.up - middle).sqrMagnitude < openWithin * openWithin;
            }
            leaf.enabled = !isWanted && share <= 0f;
            float next = Mathf.MoveTowards(share, isWanted ? 1f : 0f, Time.deltaTime / swingTime);
            if (next == share)
            {
                return;
            }
            share = next;
            transform.localRotation = shut * Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, share), 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.TransformPoint(doorway), 0.15f);
        }
    }
}
