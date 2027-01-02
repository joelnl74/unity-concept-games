using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// One red area on the floor. Its edge shows where the attack lands, and it fills up from the attacker to the
    /// edge until it does.
    /// </summary>
    public sealed class ThreatView : MonoBehaviour
    {
        private const int CurvePoints = 32;
        private const float DropShare = 0.7f;
        private const float DropMetres = 9f;
        private const float SmallestShadow = 0.3f;

        /// <summary>Not from the feet of an archer, but from the bow in front.</summary>
        private const float BowMetres = 0.7f;
        private static readonly int ColourId = Shader.PropertyToID("_Color");

        [SerializeField, Tooltip("The whole area.")]
        private MeshFilter area;
        [SerializeField, Tooltip("The part that is already full.")]
        private MeshFilter full;
        [SerializeField, Tooltip("The first lies under the figures, the second faintly over them.")]
        private LineRenderer[] edges;
        [SerializeField, Tooltip("What comes down on it. Only for the bones of the boss.")]
        private SpriteRenderer falling;
        [SerializeField, Tooltip("It takes one of these.")]
        private Sprite[] bones;
        [SerializeField, Tooltip("On the floor where the bone lands. It grows until then.")]
        private SpriteRenderer fallingShadow;

        private readonly Vector3[] points = new Vector3[CurvePoints + 1];
        private readonly int[] triangles = new int[CurvePoints * 3];
        private MaterialPropertyBlock block;
        private MeshRenderer areaPicture;
        private MeshRenderer fullPicture;
        private float shownStrength = 1f;
        private float shownEdgeStrength = 1f;
        private Mesh mesh;
        private Threat shown;

        private void Awake()
        {
            mesh = new Mesh { name = "Threat" };
            mesh.MarkDynamic();
            area.sharedMesh = mesh;
            full.sharedMesh = mesh;
            block = new MaterialPropertyBlock();
            areaPicture = area.GetComponent<MeshRenderer>();
            fullPicture = full.GetComponent<MeshRenderer>();
            foreach (LineRenderer edge in edges)
            {
                edge.useWorldSpace = false;
                edge.loop = true;
                edge.positionCount = CurvePoints;
            }
            for (int i = 0; i < CurvePoints; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % CurvePoints + 1;
            }
        }

        private void OnDestroy() => Destroy(mesh);

        /// <param name="strength">How strong the red inside is.</param>
        /// <param name="edgeStrength">How strong its line is.</param>
        public void Show(in Threat threat, float strength, float edgeStrength)
        {
            bool isVisible = threat.IsActive && !threat.IsHarmless;
            if (gameObject.activeSelf != isVisible)
            {
                gameObject.SetActive(isVisible);
            }
            if (!isVisible)
            {
                return;
            }
            if (IsAnotherOne(threat))
            {
                Draw(threat);
                falling.sprite = bones[Random.Range(0, bones.Length)];
            }
            shown = threat;
            if (!Mathf.Approximately(strength, shownStrength))
            {
                shownStrength = strength;
                Fill(areaPicture, strength);
                Fill(fullPicture, strength);
            }
            if (!Mathf.Approximately(edgeStrength, shownEdgeStrength))
            {
                shownEdgeStrength = edgeStrength;
                foreach (LineRenderer edge in edges)
                {
                    Fill(edge, edgeStrength);
                }
            }
            // A lane fills along its length, the others to all sides
            full.transform.localScale = threat.Shape == ThreatShape.Lane
                ? new Vector3(threat.Share, 1f, 1f)
                : Vector3.one * threat.Share;
            ShowFalling(threat);
        }

        private void Fill(Renderer part, float strength)
        {
            Color colour = part.sharedMaterial.GetColor(ColourId);
            colour.a *= strength;
            block.SetColor(ColourId, colour);
            part.SetPropertyBlock(block);
        }

        private bool IsAnotherOne(in Threat threat)
        {
            return threat.Shape != shown.Shape || threat.Place != shown.Place || threat.Direction != shown.Direction ||
                !Mathf.Approximately(threat.Reach, shown.Reach);
        }

        private void Draw(in Threat threat)
        {
            transform.localPosition = threat.Place;
            float angle = threat.Shape == ThreatShape.Circle ? 0f : Mathf.Atan2(threat.Direction.y, threat.Direction.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            points[0] = Vector3.zero;
            for (int i = 0; i < CurvePoints; i++)
            {
                points[i + 1] = PointAt(threat, (float)i / CurvePoints);
            }
            mesh.Clear();
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            foreach (LineRenderer edge in edges)
            {
                for (int i = 0; i < CurvePoints; i++)
                {
                    edge.SetPosition(i, points[i + 1]);
                }
            }
        }

        /// <summary>A point on the edge, when the attack goes to the right.</summary>
        private static Vector3 PointAt(in Threat threat, float share)
        {
            switch (threat.Shape)
            {
                case ThreatShape.Circle:
                    return OnCircle(share * 360f, threat.Reach);
                case ThreatShape.Cone:
                    // The first point is the tip, so that the edge closes there
                    return share <= 0f
                        ? Vector3.zero
                        : OnCircle(Mathf.Lerp(-threat.Width, threat.Width, (share * CurvePoints - 1f) / (CurvePoints - 2f)), threat.Reach);
                default:
                    bool isFar = share >= 0.25f && share < 0.75f;
                    return new Vector3(isFar ? threat.Reach : BowMetres, share < 0.5f ? -threat.Width : threat.Width);
            }
        }

        private static Vector3 OnCircle(float degrees, float radius)
        {
            return new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;
        }

        private void ShowFalling(in Threat threat)
        {
            falling.enabled = threat.Kind == EnemyKind.Boss && threat.Shape == ThreatShape.Circle && threat.Share > DropShare;
            fallingShadow.enabled = falling.enabled;
            if (falling.enabled)
            {
                float left = (1f - threat.Share) / (1f - DropShare);
                fallingShadow.transform.localScale = Vector3.one * Mathf.Lerp(SmallestShadow, 1f, 1f - left);
                falling.transform.localPosition = new Vector3(0f, left * DropMetres);
            }
        }
    }
}
