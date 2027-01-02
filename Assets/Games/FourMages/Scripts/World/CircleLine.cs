using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A thin circle on the floor. It is drawn as a line, so it is one pixel wide at every size.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class CircleLine : MonoBehaviour
    {
        private const int PointCount = 64;

        private LineRenderer line;
        private float shownRadius;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = PointCount;
        }

        public void Show(Vector2 centre, float radius, Color tint)
        {
            transform.localPosition = centre;
            line.startColor = tint;
            line.endColor = tint;
            if (Mathf.Approximately(radius, shownRadius))
            {
                return;
            }
            shownRadius = radius;
            for (int i = 0; i < PointCount; i++)
            {
                float angle = i * Mathf.PI * 2f / PointCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }
    }
}
