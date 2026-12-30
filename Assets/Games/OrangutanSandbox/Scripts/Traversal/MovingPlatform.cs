using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Goes back and forth, and can turn while it does. Needs a Contact Support for the holds on it to follow its speed.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MovingPlatform : MonoBehaviour
    {
        [Tooltip("To the far end, along its own axes from where it stands in the scene, m. It goes as far the other way.")]
        [SerializeField] private Vector3 travel = new Vector3(3f, 0f, 0f);
        [Tooltip("Turn to either side around the vertical, degrees.")]
        [SerializeField, Range(0f, 180f)] private float turnDegrees;
        [Tooltip("There and back, s.")]
        [SerializeField, Min(0.5f)] private float periodSeconds = 6f;

        private Rigidbody body;
        private Vector3 home;
        private Quaternion homeTurn;
        private double startedAt;       // a float loses its last digits after an hour of play, and the speed of the holds would jitter

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            home = transform.position;
            homeTurn = transform.rotation;
            startedAt = Time.fixedTimeAsDouble;
        }

        private void FixedUpdate()
        {
            float share = (float)((Time.fixedTimeAsDouble - startedAt) / periodSeconds % 1.0);
            float swing = Mathf.Sin(share * 2f * Mathf.PI);
            body.MovePosition(home + homeTurn * travel * swing);
            body.MoveRotation(homeTurn * Quaternion.Euler(0f, turnDegrees * swing, 0f));
        }

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying)
            {
                return;
            }
            Gizmos.color = new Color(1f, 0.4f, 0.8f);
            Vector3 way = transform.rotation * travel;
            Gizmos.DrawLine(transform.position - way, transform.position + way);
        }
    }
}
