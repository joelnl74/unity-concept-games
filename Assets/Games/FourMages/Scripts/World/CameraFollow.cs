using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Keeps your mage in view and stops a little past the edge of the floor.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0f), Tooltip("Time to catch up with the mage, seconds.")]
        private float catchUpSeconds = 0.12f;
        [SerializeField, Tooltip("How far past the floor you can see, metres. Keeps a mage by the wall clear of the on-screen info.")]
        private Vector2 edge = new Vector2(9f, 5f);

        private Camera view;
        private Vector2 limit;
        private Vector2 velocity;

        private void Awake() => view = GetComponent<Camera>();

        public void Init(Vector2 arenaHalfSize)
        {
            var visible = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
            limit = Vector2.Max(Vector2.zero, arenaHalfSize + edge - visible);
        }

        private void LateUpdate()
        {
            Vector2 wanted = target.position;
            wanted = new Vector2(Mathf.Clamp(wanted.x, -limit.x, limit.x), Mathf.Clamp(wanted.y, -limit.y, limit.y));
            Vector2 next = Vector2.SmoothDamp(transform.position, wanted, ref velocity, catchUpSeconds);
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }
    }
}
