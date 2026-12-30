using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Shows the one thing Space would use right now: a white ring with a dark edge around the hold, or around the
    /// cart, which then also lights up.
    /// Nothing else is ever marked, and nothing is marked when Space would only jump or let go, or when the marker would
    /// only be in the way (see OrangutanController.MarksTarget).
    /// </summary>
    [DefaultExecutionOrder(60)]     // after the camera, which the ring faces
    public class TargetHighlight : MonoBehaviour
    {
        public Grip Shown { get; private set; }
        public bool CartShown { get; private set; }

        const float RingTube = 0.12f, EdgeTube = 0.24f;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("The white ring. Its mesh is made when the game starts.")]
        [SerializeField] MeshFilter ringFilter;
        [Tooltip("The dark edge around it.")]
        [SerializeField] MeshFilter edgeFilter;
        [Tooltip("Second skin over the cart while Space would drop into it.")]
        [SerializeField] Material cartMaterial;
        [SerializeField] Color cartGlow = new Color(1.35f, 0.95f, 0.2f, 0.55f);

        [Header("Size")]
        [Tooltip("Ring size per metre from the camera, so it looks equally big everywhere.")]
        [SerializeField, Min(0f)] float sizePerMetre = 0.032f;
        [Tooltip("Smallest and largest ring around a hold, m.")]
        [SerializeField] Vector2 sizeRange = new Vector2(0.26f, 0.6f);
        [Tooltip("Ring around the cart, m.")]
        [SerializeField, Min(0f)] float cartSize = 1.75f;
        [Tooltip("Beats per second, times 2 pi.")]
        [SerializeField, Min(0f)] float pulse = 7f;

        SandboxGame game;
        Transform ring;
        Mesh ringMesh, edgeMesh;
        Material cartMat;
        readonly List<GameObject> cartShell = new List<GameObject>();
        float shownAt, tubeShown = 1f;

        public void Init(SandboxGame g)
        {
            game = g;
            ringMesh = Torus(1f, RingTube, 40, 8);
            edgeMesh = Torus(1f, EdgeTube, 40, 8);
            ringFilter.sharedMesh = ringMesh;
            edgeFilter.sharedMesh = edgeMesh;
            ring = ringFilter.transform;
            cartMat = new Material(cartMaterial);

            // a second skin over every part of the cart, so it turns and steers along with it
            foreach (var mf in game.Cart.GetComponentsInChildren<MeshFilter>())
            {
                var s = Shell("Highlight", mf.sharedMesh, mf.sharedMesh.subMeshCount, cartMat, mf.transform);
                s.SetActive(false);
                cartShell.Add(s);
            }
            ring.gameObject.SetActive(false);
        }

        static GameObject Shell(string n, Mesh mesh, int parts, Material mat, Transform parent)
        {
            var go = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            var mats = new Material[parts];
            for (int i = 0; i < parts; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static Mesh Torus(float radius, float tube, int around, int sides)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < around; i++)
                for (int j = 0; j < sides; j++)
                {
                    float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / sides;
                    var axis = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    var normal = axis * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(axis * radius + normal * tube);
                    n.Add(normal);
                    int i2 = (i + 1) % around, j2 = (j + 1) % sides;
                    int p = i * sides + j, q = i2 * sides + j, r = i2 * sides + j2, s = i * sides + j2;
                    t.AddRange(new[] { p, q, r, p, r, s });
                }
            var m = new Mesh { name = "TargetRing" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            return m;
        }

        /// <summary>The ring with another thickness, so the big one around the cart does not look clumsy.</summary>
        static Vector3[] TubeOf(float tube)
        {
            var m = Torus(1f, tube, 40, 8);
            var v = m.vertices;
            Destroy(m);
            return v;
        }

        void LateUpdate()
        {
            var ape = game.Ape;
            bool mark = !game.InputBlocked && ape.MarksTarget, cart = mark && ape.CartTargeted;
            var grip = mark && !cart ? ape.Target : null;
            if (cart != CartShown)
            {
                CartShown = cart;
                shownAt = Time.time;
                foreach (var s in cartShell) s.SetActive(cart);
            }
            if (grip != Shown)
            {
                Shown = grip;
                shownAt = Time.time;
            }
            if (ring.gameObject.activeSelf != (grip != null || cart)) ring.gameObject.SetActive(grip != null || cart);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * pulse);
            if (cart) cartMat.SetColor(ColorId, new Color(cartGlow.r, cartGlow.g, cartGlow.b, cartGlow.a + 0.25f * beat));
            if (grip == null && !cart) return;
            var at = cart ? game.Cart.transform.position + Vector3.up * 0.9f : ape.TargetPoint;
            var cam = game.Cam.Cam.transform;
            float away = (at - cam.position).magnitude;
            float size = (cart ? cartSize : Mathf.Clamp(away * sizePerMetre, sizeRange.x, sizeRange.y)) * (1f + 0.06f * beat);
            ring.SetPositionAndRotation(at, cam.rotation);
            float thin = cart ? 0.4f : 1f;
            if (thin != tubeShown) { tubeShown = thin; ringMesh.vertices = TubeOf(RingTube * thin); edgeMesh.vertices = TubeOf(EdgeTube * thin); }
            ring.localScale = Vector3.one * (size * (1f + 0.8f * Mathf.Exp(-(Time.time - shownAt) * 14f)));   // snaps onto a new hold
        }

        void OnDestroy()
        {
            Destroy(ringMesh);
            Destroy(edgeMesh);

            Destroy(cartMat);
        }
    }
}
