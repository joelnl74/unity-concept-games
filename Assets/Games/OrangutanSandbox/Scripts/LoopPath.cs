using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A closed centre line the golf cart follows when nobody is driving. Its children are the points, in order: move,
    /// add or delete them in the scene. A town may have several; the cart takes the one it was driving along.
    /// </summary>
    public class LoopPath : MonoBehaviour
    {
        [Tooltip("The empty cart may also go round against the order of the points. Otherwise it stops when it is left facing that way.")]
        [SerializeField] bool isTwoWay;

        readonly List<Vector3> pts = new List<Vector3>();
        readonly List<float> dist = new List<float>();
        public float Length { get; private set; }
        public bool IsTwoWay => isTwoWay;

        /// <summary>Reads the points again. Call this after moving them while the game runs.</summary>
        [ContextMenu("Read Points Again")]
        public void Rebuild()
        {
            pts.Clear();
            dist.Clear();
            foreach (Transform t in transform) pts.Add(t.position);
            if (pts.Count < 3) Debug.LogError("[OrangutanSandbox] The cart loop needs at least three points", this);
            float d = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                dist.Add(d);
                d += Vector3.Distance(pts[i], pts[(i + 1) % pts.Count]);
            }
            Length = d;
        }

        public Vector3 At(float s)
        {
            s = Mathf.Repeat(s, Length);
            int lo = 0, hi = pts.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (dist[mid] <= s) lo = mid; else hi = mid - 1;
            }
            var a = pts[lo];
            var b = pts[(lo + 1) % pts.Count];
            float seg = Mathf.Max(0.01f, Vector3.Distance(a, b));
            return Vector3.Lerp(a, b, (s - dist[lo]) / seg);
        }

        /// <summary>Which way the points lead on from there.</summary>
        public Vector3 Direction(float s) => (At(s + 2f) - At(s)).normalized;

        /// <summary>Radius of the bend there, m. Very large where it is straight.</summary>
        public float Bend(float s) => 4f / Mathf.Max(0.0001f, Vector3.Angle(Direction(s - 3f), Direction(s + 1f)) * Mathf.Deg2Rad);

        /// <summary>Distance along the loop of the closest point, and how far away that point is on the ground.</summary>
        public float Closest(Vector3 p, out float offset)
        {
            float best = float.MaxValue, bestS = 0f;
            p.y = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
                a.y = b.y = 0f;
                var ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < best) { best = d; bestS = dist[i] + t * ab.magnitude; }
            }
            offset = Mathf.Sqrt(best);
            return bestS;
        }

        /// <summary>Signed distance from one point on the loop to another, the short way round.</summary>
        public float Gap(float from, float to)
        {
            float g = Mathf.Repeat(to - from, Length);
            return g > Length * 0.5f ? g - Length : g;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f);
            int n = transform.childCount;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = transform.GetChild(i).position, b = transform.GetChild((i + 1) % n).position;
                Gizmos.DrawLine(a + Vector3.up * 0.1f, b + Vector3.up * 0.1f);
            }
        }

        void OnDrawGizmosSelected()
        {
            foreach (Transform t in transform) Gizmos.DrawSphere(t.position, 0.25f);
        }
    }
}
