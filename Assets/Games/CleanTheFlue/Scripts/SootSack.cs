using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>The burlap sack by the hearth. Grows as it fills; click it (or press E) to sell.</summary>
    public class SootSack : MonoBehaviour
    {
        Transform body;
        Material mat;
        float fill, punch;
        static readonly Color Normal = new Color(0.95f, 0.9f, 0.82f);
        static readonly Color Full = new Color(1f, 0.55f, 0.45f);
        public bool IsFull;

        public void Init(Vector3 pos)
        {
            transform.position = pos;
            mat = GameAssets.Lit(Normal, "burlap", 1, 1, 0.05f);
            body = new GameObject("SackBody").transform;
            body.SetParent(transform, false);
            Make.Prim(PrimitiveType.Sphere, "Sack", body, new Vector3(0, 0.4f, 0), new Vector3(0.75f, 0.85f, 0.7f), mat);
            Make.Prim(PrimitiveType.Cylinder, "Neck", body, new Vector3(0, 0.86f, 0), new Vector3(0.22f, 0.1f, 0.22f), mat);
            Make.Prim(PrimitiveType.Cylinder, "Tie", body, new Vector3(0, 0.84f, 0), new Vector3(0.25f, 0.025f, 0.25f),
                GameAssets.Lit(new Color(0.4f, 0.28f, 0.15f)));
            // generous click target
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.5f, 0);
            col.size = new Vector3(0.95f, 1.05f, 0.9f);
            SetFill(0f);
        }

        public void SetFill(float f) { fill = Mathf.Clamp01(f); }
        public void Punch() { punch = 1f; }

        void Update()
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
            float s = Mathf.Lerp(0.55f, 1.1f, fill) * (1f + Mathf.Sin(punch * Mathf.PI) * 0.12f);
            if (IsFull) s *= 1f + Mathf.Sin(Time.time * 8f) * 0.03f;
            body.localScale = new Vector3(s, s, s);
            mat.color = Color.Lerp(mat.color, IsFull ? Color.Lerp(Normal, Full, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : Normal, Time.deltaTime * 8f);
        }
    }
}
