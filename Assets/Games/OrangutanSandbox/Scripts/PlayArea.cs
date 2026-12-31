using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Where the game is played. An unseen wall stands on the outline, right in the fence, quay or thicket that shows why you
    /// cannot go on. The camera and the aim ignore the wall. If the orangutan or the cart gets past it all the same, they are
    /// put back on the road.
    /// </summary>
    public class PlayArea : MonoBehaviour
    {
        const float Thick = 2f;

        [Tooltip("Its children are the corners, anticlockwise seen from above: move, add or delete them in the scene.")]
        [SerializeField] Transform outline;
        [Tooltip("Lowest point of the unseen wall, m.")]
        [SerializeField] float bottom = -12f;
        [Tooltip("Highest point of the unseen wall, m.")]
        [SerializeField] float top = 70f;
        [Tooltip("How far the wall reaches inside the outline, m.")]
        [SerializeField] float overlap = 0.10f;
        [SerializeField] PhysicsMaterial surface;
        [Tooltip("Seconds outside before they are put back on the road.")]
        [SerializeField, Min(0f)] float patience = 0.5f;

        readonly List<Vector2> corners = new List<Vector2>();
        SandboxGame game;
        float outFor;

        public void Init(SandboxGame g)
        {
            game = g;
            foreach (Transform t in outline) corners.Add(new Vector2(t.position.x, t.position.z));
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % corners.Count], d = b - a;
                var outward = new Vector2(d.y, -d.x).normalized;
                var mid = (a + b) / 2f + outward * (Thick / 2f - overlap);
                var wall = new GameObject("Wall") { layer = Layers.PlayArea };
                wall.transform.SetParent(transform, false);
                wall.transform.SetPositionAndRotation(new Vector3(mid.x, (bottom + top) / 2f, mid.y), Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
                var box = wall.AddComponent<BoxCollider>();
                box.size = new Vector3(Thick, top - bottom, d.magnitude + Thick);
                box.sharedMaterial = surface;
            }
        }

        public bool Contains(Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = corners.Count - 1; i < corners.Count; j = i++)
            {
                Vector2 a = corners[i], b = corners[j];
                if (a.y > p.z != b.y > p.z && p.x < (b.x - a.x) * (p.z - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        void FixedUpdate()
        {
            if (game == null) return;
            bool ape = Contains(game.Ape.transform.position), cart = game.Cart.IsMirror || Contains(game.Cart.transform.position);
            outFor = ape && cart ? 0f : outFor + Time.fixedDeltaTime;
            if (outFor < patience) return;
            outFor = 0f;
            if (!cart) game.Cart.ResetNear(game.Cart.transform.position);
            if (ape || game.Ape.State == ApeState.Cart) return;
            var loop = game.Level.NearestLoop(game.Ape.transform.position);
            game.Ape.Teleport(loop.At(loop.Closest(game.Ape.transform.position, out _)) + Vector3.up * 0.5f);
        }

        void OnDrawGizmos()
        {
            if (outline == null) return;
            Gizmos.color = new Color(1f, 0.45f, 0.35f);
            for (int i = 0; i < outline.childCount; i++)
            {
                Vector3 a = outline.GetChild(i).position, b = outline.GetChild((i + 1) % outline.childCount).position;
                Gizmos.DrawLine(a, b);
                Gizmos.DrawLine(a, a + Vector3.up * 6f);
                Gizmos.DrawLine(a + Vector3.up * 6f, b + Vector3.up * 6f);
            }
        }
    }
}
