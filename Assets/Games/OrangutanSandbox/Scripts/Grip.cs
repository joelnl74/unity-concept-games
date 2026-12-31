using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A hold the orangutan can hang from: a single point, or with two markers the whole length of a bar or edge. Move,
    /// duplicate or delete these in the scene: the level finds them by itself.
    /// The gizmo shows where the hand goes and where the body hangs.
    /// </summary>
    public class Grip : MonoBehaviour
    {
        private const float EndMargin = 0.08f;      // a hand needs this much bar past its middle, m
        private const float GizmoHand = 0.12f, GizmoHang = 0.85f, GizmoBody = 0.3f;

        [Tooltip("Decides when Space picks this hold and what it sounds like.")]
        [SerializeField] private GripKind kind;

        [Header("Identity")]
        [Tooltip("Name of this hold on the thing it belongs to, for example front_bar. Together with the Placement Id of the Contact Support above it, it must be unique. Empty: the name of this object.")]
        [SerializeField] private string contactId = "";

        [Header("A stretch of bar or edge")]
        [Tooltip("Empty: a single point, right here. Or two child objects: the start and the end of what can be held.")]
        [SerializeField] private Transform[] spanMarkers = new Transform[0];

        [Header("Who can take it, and from where")]
        [Tooltip("Off while it is broken, covered or folded away. Whoever is holding on falls.")]
        [SerializeField] private bool isUsable = true;
        [Tooltip("Hands that can take it.")]
        [SerializeField] private HandMask hands = HandMask.Both;
        [Tooltip("What can be done on it.")]
        [SerializeField] private GripActions actions = GripActions.Hang | GripActions.Swing;
        [Tooltip("The side the body has to be on, as a direction away from the hold in this object's own axes. Zero: any side.")]
        [SerializeField] private Vector3 approachNormal;
        [Tooltip("How far from that direction still counts, degrees. 90 is everything on that side of a wall.")]
        [SerializeField, Range(10f, 180f)] private float approachAngle = 90f;

        [Header("Room")]
        [Tooltip("Away from the wall it is on, in this object's own axes. Zero for a bar with air all round.")]
        [SerializeField] private Vector3 surfaceNormal;
        [Tooltip("Free room for a swinging body, m. Less than an arm (0.92) means that it braces against the wall. 0: not measured, treated as free.")]
        [SerializeField, Min(0f)] private float clearance;

        private ContactSupport support;
        private bool isLinked;
        private string cachedName;
        private GripId cachedId;

        /// <summary>Raised at the moment this hold is switched off, destroyed or made unusable.</summary>
        public event Action<Grip> Lost;

        /// <summary>Cached, because reading a GameObject's name makes garbage.</summary>
        public string Name => cachedName ??= name;
        public Vector3 Position => transform.position;
        public GripKind Kind => kind;
        /// <summary>Leads up to a roof, not onwards along the street.</summary>
        public bool Ledge => kind == GripKind.Ledge;
        public HandMask Hands => hands;
        public GripActions Actions => actions;
        /// <summary>Free room for a swinging body, m. 0 is not measured.</summary>
        public float ClearanceMetres => clearance;
        public bool IsSpan => spanMarkers.Length == 2 && spanMarkers[0] != null && spanMarkers[1] != null;
        /// <summary>How many markers are assigned; 0 and 2 are right.</summary>
        public int MarkerCount => spanMarkers.Length;
        /// <summary>The usable ends, in the world. Both are the hold itself for a single point.</summary>
        public Vector3 Start => SpanEnd(0, 1);
        public Vector3 End => SpanEnd(1, 0);
        /// <summary>Away from the wall, in the world; zero when there is no wall.</summary>
        public Vector3 SurfaceNormal => Turned(surfaceNormal);
        /// <summary>The side the body has to be on, in the world; zero when any side will do.</summary>
        public Vector3 ApproachNormal => Turned(approachNormal);
        public string ContactId => contactId;
        /// <summary>Placement and contact ID in words, for messages.</summary>
        public string IdText => (Support != null ? support.PlacementId : "") + "/" + (string.IsNullOrEmpty(contactId) ? Name : contactId);

        /// <summary>What it is on, or null when it stands on its own. Such a hold is taken to be still.</summary>
        public ContactSupport Support
        {
            get
            {
                Link();
                return support;
            }
        }

        public GripId Id
        {
            get
            {
                Link();
                return cachedId;
            }
        }

        public bool IsUsable
        {
            get => isUsable && isActiveAndEnabled;
            set
            {
                bool isLost = isUsable && !value;
                isUsable = value;
                if (isLost)
                {
                    Lost?.Invoke(this);
                }
            }
        }

        /// <summary>The other player has the only place on it.</summary>
        public bool IsTaken { get; set; }

        /// <summary>Whoever hangs on it or flies to it falls, with the speed they had. For when the other player was first.</summary>
        public void ShakeOff() => Lost?.Invoke(this);

        /// <summary>Safe to ask about a hold that may have been destroyed.</summary>
        public static bool IsAlive(Grip grip)
        {
            return grip != null && grip.IsUsable;
        }

        private void OnEnable()
        {
            isLinked = false;
        }

        private void OnDisable()
        {
            Lost?.Invoke(this);
        }

        private void OnTransformParentChanged()
        {
            isLinked = false;
        }

        private void Link()
        {
            // in the editor the hierarchy and the names change all the time
            if (isLinked && Application.isPlaying)
            {
                return;
            }
            support = GetComponentInParent<ContactSupport>(true);
            cachedName = name;
            cachedId = GripId.From(support != null ? support.PlacementId : "", string.IsNullOrEmpty(contactId) ? cachedName : contactId);
            isLinked = true;
        }

        // ------------------------------------------------------------------ points
        /// <summary>The spot on the hold closest to a position.</summary>
        public Vector3 Closest(Vector3 world)
        {
            return ClosestToLine(world, Vector3.zero, 0f);
        }

        /// <summary>The spot on the hold closest to a straight path between two points.</summary>
        public Vector3 ClosestToPath(Vector3 from, Vector3 to)
        {
            return ClosestToLine(from, to - from, 1f);
        }

        /// <summary>The spot on the hold closest to a ray.</summary>
        public Vector3 ClosestToRay(Ray ray)
        {
            return ClosestToLine(ray.origin, ray.direction, float.MaxValue);
        }

        private Vector3 ClosestToLine(Vector3 from, Vector3 direction, float most)
        {
            Vector3 start = Start, bar = End - start, gap = from - start;
            float barLength2 = bar.sqrMagnitude, pathLength2 = direction.sqrMagnitude;
            if (barLength2 < 1e-8f)
            {
                return start;
            }
            if (pathLength2 < 1e-9f)
            {
                return start + bar * Mathf.Clamp01(Vector3.Dot(gap, bar) / barLength2);
            }
            float cross = Vector3.Dot(direction, bar), c = Vector3.Dot(direction, gap), f = Vector3.Dot(bar, gap);
            float denominator = pathLength2 * barLength2 - cross * cross;
            // when they are parallel the start of the path decides
            float along = denominator > 1e-6f * pathLength2 * barLength2 ? Mathf.Clamp((cross * f - c * barLength2) / denominator, 0f, most) : 0f;
            float t = Mathf.Clamp01((cross * along + f) / barLength2);
            // the bar may have ended before that, so look again from where it ended
            along = Mathf.Clamp((cross * t - c) / pathLength2, 0f, most);
            return start + bar * Mathf.Clamp01((cross * along + f) / barLength2);
        }

        private Vector3 SpanEnd(int index, int other)
        {
            if (!IsSpan)
            {
                return Position;
            }
            Vector3 end = spanMarkers[index].position, far = spanMarkers[other].position;
            return Vector3.MoveTowards(end, (end + far) * 0.5f, EndMargin);
        }

        private Vector3 Turned(Vector3 local)
        {
            return local == Vector3.zero ? Vector3.zero : transform.rotation * local.normalized;
        }

        // ------------------------------------------------------------------ moving along with what it is on
        /// <summary>A world point in this hold's own space, m. Keep this while holding on, not the world position.</summary>
        public Vector3 ToLocal(Vector3 world)
        {
            return ContactSupport.ToLocal(transform, world);
        }

        public Vector3 ToWorld(Vector3 local)
        {
            return ContactSupport.ToWorld(transform, local);
        }

        /// <summary>How fast a point on the hold moves in the world, m/s. Zero for a hold on a building.</summary>
        public Vector3 VelocityAt(Vector3 world)
        {
            return Support != null && support.CanMove ? support.VelocityAt(world) : Vector3.zero;
        }

        /// <summary>Everything that choosing a hold may know about this one, as it is now.</summary>
        public GripSnapshot Snapshot()
        {
            Vector3 position = Position;
            GripSnapshot snapshot = new GripSnapshot
            {
                Id = Id,
                OwnerId = support != null ? support.Id : default,
                Start = IsSpan ? Start : position,
                End = IsSpan ? End : position,
                Kind = kind,
                Hands = hands,
                Actions = actions,
                IsEnabled = IsUsable && !IsTaken,
                ApproachNormal = ApproachNormal,
                ApproachCos = Mathf.Cos(approachAngle * Mathf.Deg2Rad),
                SurfaceNormal = SurfaceNormal,
                ClearanceMetres = clearance,
                Position = position,
                Rotation = transform.rotation,
            };
            if (support != null && support.CanMove)
            {
                snapshot.LinearVelocity = support.LinearVelocity;
                snapshot.AngularVelocity = support.AngularVelocity;
                snapshot.VelocityOrigin = support.VelocityOrigin;
            }
            return snapshot;
        }

        // ------------------------------------------------------------------ gizmos
        private void OnDrawGizmos()
        {
            Gizmos.color = GizmoColour();
            Gizmos.DrawSphere(transform.position, IsSpan ? GizmoHand * 0.5f : GizmoHand);
            if (IsSpan)
            {
                Gizmos.DrawLine(Start, End);
                Gizmos.DrawWireSphere(Start, GizmoHand);
                Gizmos.DrawWireSphere(End, GizmoHand);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = GizmoColour();
            Vector3 middle = (Start + End) * 0.5f;
            DrawHanging(middle);
            if (IsSpan)
            {
                DrawHanging(Start);
                DrawHanging(End);
            }
            Gizmos.color = new Color(0.3f, 1f, 0.9f);
            Gizmos.DrawRay(middle, ApproachNormal * 1.2f);
            Gizmos.color = new Color(1f, 0.4f, 0.8f);
            Gizmos.DrawRay(middle, SurfaceNormal * (clearance > 0f ? clearance : 0.5f));
        }

        private void DrawHanging(Vector3 hand)
        {
            Vector3 body = hand + Vector3.down * GizmoHang;
            Gizmos.DrawLine(hand, body);
            Gizmos.DrawWireSphere(body, GizmoBody);
        }

        private Color GizmoColour()
        {
            if (!isUsable)
            {
                return new Color(0.5f, 0.5f, 0.5f);
            }
            switch (kind)
            {
                case GripKind.Ledge: return new Color(0.4f, 0.8f, 1f);
                case GripKind.LampPost: return new Color(1f, 0.6f, 0.2f);
                case GripKind.Rope: return new Color(0.9f, 0.5f, 0.9f);
                case GripKind.Branch: return new Color(0.4f, 0.9f, 0.3f);
                default: return new Color(1f, 0.9f, 0.2f);
            }
        }
    }
}
