using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A piece of wall, trunk or post that can be climbed. This object sits at the foot of it: its green axis points up and
    /// its blue axis points away from the wall, or to the middle of the climbable part of a trunk. Scale is ignored.
    /// </summary>
    public class ClimbSurface : MonoBehaviour
    {
        [Tooltip("Name of this surface on the thing it belongs to. Together with the Placement Id of the Contact Support above it, it must be unique. Empty: the name of this object.")]
        [SerializeField] private string contactId = "";
        [SerializeField] private ClimbShape shape;
        [Tooltip("Foot to top edge, m.")]
        [SerializeField, Min(0.1f)] private float height = 4f;
        [Tooltip("Of a panel, m.")]
        [SerializeField, Min(0.1f)] private float width = 2f;
        [Tooltip("Of a trunk, m.")]
        [SerializeField, Min(0.05f)] private float radius = 0.35f;
        [Tooltip("How much of the way round a trunk can be climbed, degrees, with the blue axis in the middle.")]
        [SerializeField, Range(10f, 360f)] private float arc = 360f;
        [Tooltip("What is above it.")]
        [SerializeField] private ClimbTop top;
        [Tooltip("Off while it is covered or broken. Whoever is on it falls.")]
        [SerializeField] private bool isUsable = true;

        private ContactSupport support;
        private bool isLinked;
        private GripId cachedId;

        /// <summary>Raised at the moment this surface is switched off, destroyed or made unusable.</summary>
        public event Action<ClimbSurface> Lost;

        public ClimbShape Shape => shape;
        public ClimbTop Top => top;
        public float Height => height;
        public float Radius => radius;
        /// <summary>From side to side, m; all the way round for a full trunk.</summary>
        public float Width => shape == ClimbShape.Panel ? width : arc * Mathf.Deg2Rad * radius;
        /// <summary>Stepping sideways never ends.</summary>
        public bool GoesRound => shape == ClimbShape.Trunk && arc >= 359.9f;
        public string IdText => (Support != null ? support.PlacementId : "") + "/" + (string.IsNullOrEmpty(contactId) ? name : contactId);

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

        /// <summary>Safe to ask about a surface that may have been destroyed.</summary>
        public static bool IsAlive(ClimbSurface surface)
        {
            return surface != null && surface.IsUsable;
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
            if (isLinked && Application.isPlaying)
            {
                return;
            }
            support = GetComponentInParent<ContactSupport>(true);
            cachedId = GripId.From(support != null ? support.PlacementId : "", string.IsNullOrEmpty(contactId) ? name : contactId);
            isLinked = true;
        }

        // ------------------------------------------------------------------ points
        /// <summary>The spot at these coordinates, or the nearest one that is still on the surface.</summary>
        public ClimbPoint At(Vector2 coord)
        {
            coord = Fit(coord);
            Vector3 normal = Vector3.forward, local = new Vector3(-coord.x, coord.y, 0f);
            if (shape == ClimbShape.Trunk)
            {
                float angle = coord.x / radius;
                normal = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                local = normal * radius + Vector3.up * coord.y;
            }
            Quaternion turn = transform.rotation;
            ClimbPoint at = new ClimbPoint
            {
                Surface = this,
                Coord = coord,
                Point = ContactSupport.ToWorld(transform, local),
                Normal = turn * normal,
                Up = turn * Vector3.up,
            };
            at.Along = Vector3.Cross(at.Normal, at.Up);
            return at;
        }

        public ClimbPoint Closest(Vector3 world)
        {
            Vector3 local = ContactSupport.ToLocal(transform, world);
            return At(new Vector2(shape == ClimbShape.Panel ? -local.x : Mathf.Atan2(-local.x, local.z) * radius, local.y));
        }

        /// <summary>
        /// Moves over the surface by metres to the right and up, and stays on it. What did not fit is in pastEdge: that is
        /// where a corner, the top or the foot begins.
        /// </summary>
        public ClimbPoint Step(Vector2 coord, Vector2 metres, out Vector2 pastEdge)
        {
            Vector2 wanted = Fit(coord) + metres;
            ClimbPoint at = At(wanted);
            pastEdge = new Vector2(GoesRound ? 0f : wanted.x - at.Coord.x, wanted.y - at.Coord.y);
            return at;
        }

        /// <summary>Straight up from here, on the top edge.</summary>
        public ClimbPoint TopEdge(Vector2 coord)
        {
            return At(new Vector2(coord.x, height));
        }

        /// <summary>Whether this position is on the climbable side.</summary>
        public bool Allows(Vector3 body)
        {
            ClimbPoint at = Closest(body);
            return Vector3.Dot(body - at.Point, at.Normal) > 0f;
        }

        /// <summary>How fast a point on the surface moves in the world, m/s.</summary>
        public Vector3 VelocityAt(Vector3 world)
        {
            return Support != null && support.CanMove ? support.VelocityAt(world) : Vector3.zero;
        }

        private Vector2 Fit(Vector2 coord)
        {
            float half = Width * 0.5f;
            coord.x = GoesRound ? Mathf.Repeat(coord.x + half, half * 2f) - half : Mathf.Clamp(coord.x, -half, half);
            coord.y = Mathf.Clamp(coord.y, 0f, height);
            return coord;
        }

        // ------------------------------------------------------------------ gizmos
        private void OnDrawGizmos()
        {
            Draw(0.45f);
        }

        private void OnDrawGizmosSelected()
        {
            Draw(1f);
            ClimbPoint middle = At(new Vector2(0f, height * 0.5f));
            Gizmos.DrawRay(middle.Point, middle.Normal * 0.8f);
        }

        private void Draw(float alpha)
        {
            Color side = isUsable ? new Color(0.7f, 0.5f, 1f, alpha) : new Color(0.5f, 0.5f, 0.5f, alpha);
            Color edge = top == ClimbTop.Mantle ? new Color(0.3f, 1f, 0.4f, alpha) : new Color(1f, 0.6f, 0.2f, alpha);
            float half = Width * 0.5f;
            int parts = shape == ClimbShape.Panel ? 1 : 16;
            int rungs = Mathf.Max(1, Mathf.RoundToInt(height));
            for (int rung = 0; rung <= rungs; rung++)
            {
                Gizmos.color = rung == rungs ? edge : side;
                float y = height * rung / rungs;
                for (int i = 0; i < parts; i++)
                {
                    Gizmos.DrawLine(Raw(half, i, parts, y), Raw(half, i + 1, parts, y));
                }
            }
            Gizmos.color = side;
            for (int i = 0; i <= parts; i += Mathf.Max(1, parts / 4))
            {
                Gizmos.DrawLine(Raw(half, i, parts, 0f), Raw(half, i, parts, height));
            }
        }

        private Vector3 Raw(float half, int part, int parts, float y)
        {
            return At(new Vector2(-half + 2f * half * part / parts, y)).Point;
        }
    }
}
