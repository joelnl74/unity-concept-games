using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>One triangle of a model, to measure exactly how deep something is in it. Colliders are too coarse for a can at the lips.</summary>
    public readonly struct MeshFace
    {
        public readonly Vector3 A, B, C, Normal;
        private readonly Vector2 low, high;      // seen from above

        public MeshFace(Vector3 a, Vector3 b, Vector3 c)
        {
            A = a;
            B = b;
            C = c;
            Normal = Vector3.Cross(b - a, c - a).normalized;
            low = new Vector2(Mathf.Min(a.x, b.x, c.x), Mathf.Min(a.z, b.z, c.z));
            high = new Vector2(Mathf.Max(a.x, b.x, c.x), Mathf.Max(a.z, b.z, c.z));
        }

        public bool IsNear(Vector3 p, float room) => p.x > low.x - room && p.x < high.x + room && p.z > low.y - room && p.z < high.y + room;

        public bool Holds(Vector3 p) => Vector3.Dot(Vector3.Cross(B - A, p - A), Normal) >= 0f && Vector3.Dot(Vector3.Cross(C - B, p - B), Normal) >= 0f
            && Vector3.Dot(Vector3.Cross(A - C, p - C), Normal) >= 0f;

        public float Distance(Vector3 p)
        {
            float d = Vector3.Dot(p - A, Normal);
            bool isFlat = Normal == Vector3.zero;        // models have triangles without any area: those would be 0 m from everywhere
            return !isFlat && Holds(p - Normal * d) ? Mathf.Abs(d) : Mathf.Min(ToEdge(p, A, B), Mathf.Min(ToEdge(p, B, C), ToEdge(p, C, A)));
        }

        private static float ToEdge(Vector3 p, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            return (p - from - way * Mathf.Clamp01(Vector3.Dot(p - from, way) / Mathf.Max(1e-12f, way.sqrMagnitude))).magnitude;
        }

        /// <summary>1 or -1 when this face is straight above p: 1 when it shows p its back. 0 when it is elsewhere.</summary>
        private int Beyond(Vector3 p)
        {
            if (!IsNear(p, 0f))
            {
                return 0;
            }
            float Side(Vector3 u, Vector3 v) => (v.x - u.x) * (p.z - u.z) - (v.z - u.z) * (p.x - u.x);
            float a = Side(A, B), b = Side(B, C), c = Side(C, A);
            if (Mathf.Abs(Normal.y) < 1e-6f || !(a > 0f && b > 0f && c > 0f || a < 0f && b < 0f && c < 0f))
            {
                return 0;
            }
            float y = A.y - (Normal.x * (p.x - A.x) + Normal.z * (p.z - A.z)) / Normal.y;
            return y <= p.y ? 0 : Normal.y > 0f ? 1 : -1;
        }

        /// <summary>All of a model, in its own space.</summary>
        public static List<MeshFace> Of(Mesh mesh)
        {
            Vector3[] at = mesh.vertices;
            int[] corners = mesh.triangles;
            var all = new List<MeshFace>(corners.Length / 3);
            for (int i = 0; i < corners.Length; i += 3)
            {
                all.Add(new MeshFace(at[corners[i]], at[corners[i + 1]], at[corners[i + 2]]));
            }
            return all;
        }

        /// <summary>How deep a point is inside closed shapes, m. 0 outside. Quick, but blind when a shape has a hole: see Depth.</summary>
        public static float DepthInClosed(List<MeshFace> shape, Vector3 p)
        {
            int above = 0;
            foreach (MeshFace side in shape)
            {
                above += side.Beyond(p);
            }
            return above > 0 ? Nearest(shape, p) : 0f;
        }

        /// <summary>
        /// How deep a point is inside, m. 0 outside. By how much of the view all round is skin: right as well for a model with holes and
        /// with parts stuck into each other, such as a head.
        /// </summary>
        public static float Depth(List<MeshFace> shape, Vector3 p)
        {
            float seen = 0f;
            foreach (MeshFace side in shape)
            {
                seen += side.SolidAngle(p);
            }
            return seen > 2f * Mathf.PI ? Nearest(shape, p) : 0f;
        }

        public static float Nearest(List<MeshFace> shape, Vector3 p)
        {
            float near = float.MaxValue;
            foreach (MeshFace side in shape)
            {
                near = Mathf.Min(near, side.Distance(p));
            }
            return near;
        }

        /// <summary>How big this face looks from p, positive from behind.</summary>
        private float SolidAngle(Vector3 p)
        {
            Vector3 a = A - p, b = B - p, c = C - p;
            float la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
            return 2f * Mathf.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb);
        }
    }
}
