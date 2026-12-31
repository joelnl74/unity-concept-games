using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Goes on the root of anything that carries holds or climb surfaces: a beam, a trunk, a cart, a moving platform. Gives
    /// them a lasting identity and knows how fast they move. Runs before the orangutan, so its speed is up to date in
    /// every FixedUpdate that follows.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class ContactSupport : MonoBehaviour
    {
        [Tooltip("Lasting name of this one object in the world, for example cafe_awning_1. Set it on the placed object, not on the prefab. Never change it later: saves use it.")]
        [SerializeField] private string placementId = "";
        [Tooltip("What moves it.")]
        [SerializeField] private SupportMotion motion;

        private readonly SupportMotionTracker tracker = new SupportMotionTracker();
        private Rigidbody body;
        private GripId id;
        private string idText;      // the placement ID that "id" was made from

        public string PlacementId => placementId;
        public SupportMotion Motion => motion;

        /// <summary>Asked for every hold on it in every physics step, so it is worked out only once.</summary>
        public GripId Id
        {
            get
            {
                if (!ReferenceEquals(idText, placementId))
                {
                    idText = placementId;
                    id = GripId.From(placementId, "");
                }
                return id;
            }
        }

        public bool CanMove => motion != SupportMotion.Still;
        public Rigidbody Body => body;

        // A dynamic body knows its own speed. A kinematic one says zero when something sets its transform, so that is measured.
        private bool HasOwnVelocity => body != null && !body.isKinematic;

        /// <summary>m/s.</summary>
        public Vector3 LinearVelocity => HasOwnVelocity ? body.linearVelocity : tracker.Linear;
        /// <summary>rad/s.</summary>
        public Vector3 AngularVelocity => HasOwnVelocity ? body.angularVelocity : tracker.Angular;
        /// <summary>The point that has LinearVelocity.</summary>
        public Vector3 VelocityOrigin => HasOwnVelocity ? body.worldCenterOfMass : tracker.Origin;

        private void OnEnable()
        {
            tracker.Reset();
            body = motion == SupportMotion.Rigidbody ? GetComponentInParent<Rigidbody>() : null;
            if (motion == SupportMotion.Rigidbody && body == null)
            {
                Debug.LogError("[OrangutanSandbox] " + name + ": Contact Support > Motion is Rigidbody, but there is none on it or above it.", this);
            }
        }

        private void FixedUpdate()
        {
            if (body != null)
            {
                // the body's own pose, because the transform of an interpolated body is drawn somewhere in between
                tracker.Sample(body.position, body.rotation, Time.fixedDeltaTime);
            }
        }

        private void LateUpdate()
        {
            if (motion == SupportMotion.Animated)
            {
                tracker.Sample(transform.position, transform.rotation, Time.deltaTime);
            }
        }

        /// <summary>Speed in the world of a point that is fixed to this, turning included, m/s.</summary>
        public Vector3 VelocityAt(Vector3 world)
        {
            return LinearVelocity + Vector3.Cross(AngularVelocity, world - VelocityOrigin);
        }

        // Points are kept in metres along the object's axes, so that a scaled parent makes no difference.
        public static Vector3 ToLocal(Transform space, Vector3 world)
        {
            return Quaternion.Inverse(space.rotation) * (world - space.position);
        }

        public static Vector3 ToWorld(Transform space, Vector3 local)
        {
            return space.position + space.rotation * local;
        }

        /// <summary>For when a copy still has the ID of the original. Only runs when somebody picks it in the Inspector.</summary>
        [ContextMenu("Give A New Placement ID")]
        private void GiveNewPlacementId()
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(this, "New placement ID");
            placementId = name + "_" + System.Guid.NewGuid().ToString("N").Substring(0, 8);
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
        }
    }
}
