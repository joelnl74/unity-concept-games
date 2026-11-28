using System;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// The "needle" of this chimney: a gold ring stuck in the soot. Hidden until the cubes in front
    /// of it are scrubbed away, then it glints and can be clicked to collect.
    /// </summary>
    public class LostRing : MonoBehaviour
    {
        public const int Reward = 250;
        public bool Revealed { get; private set; }
        public bool Collected { get; private set; }
        public Vector3 WorldPos => transform.position;
        public event Action OnRevealed;
        public event Action OnCollected;

        SootColumn column;
        FireplaceFX fx;
        Transform model;
        Light glint;
        float sparkleTimer;
        Vector3 flyFrom;
        Transform flyTo;
        float flyT = -1f;

        public void Init(SootColumn column, FireplaceFX fx)
        {
            this.column = column;
            this.fx = fx;
            transform.position = column.CellCentre(column.HiddenSlot.x, column.HiddenSlot.y, column.HiddenSlot.z);

            var go = new GameObject("RingModel");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Make.Torus(0.055f, 0.018f);
            var gold = GameAssets.Emissive(new Color(1f, 0.78f, 0.3f), new Color(0.35f, 0.22f, 0.02f));
            gold.SetFloat("_Metallic", 0.9f);
            gold.SetFloat("_Glossiness", 0.85f);
            go.AddComponent<MeshRenderer>().sharedMaterial = gold;
            model = go.transform;
            // gem
            Make.Prim(PrimitiveType.Sphere, "Gem", model, new Vector3(0f, 0.075f, 0f), Vector3.one * 0.035f,
                GameAssets.Emissive(new Color(0.6f, 0.1f, 0.2f), new Color(0.6f, 0.05f, 0.15f)));

            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.12f;
            col.enabled = false; // only clickable once uncovered

            glint = Make.PointLight("Glint", transform, new Vector3(0, 0, -0.2f), new Color(1f, 0.8f, 0.4f), 0f, 1.2f);
        }

        void Update()
        {
            if (Collected)
            {
                if (flyT >= 0f && flyTo != null)
                {
                    flyT += Time.deltaTime * 1.6f;
                    float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(flyT), 3f);
                    var target = flyTo.position + flyTo.forward * 0.8f;
                    transform.position = Vector3.Lerp(flyFrom, target, e);
                    model.Rotate(0f, 720f * Time.deltaTime, 0f, Space.Self);
                    if (flyT >= 1f) gameObject.SetActive(false);
                }
                return;
            }

            model.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.3f) * 35f, 0f);

            if (!Revealed && !column.IsCoveredInFront(column.HiddenSlot))
            {
                Revealed = true;
                GetComponent<Collider>().enabled = true;
                OnRevealed?.Invoke();
            }
            if (Revealed)
            {
                glint.intensity = 0.8f + Mathf.Sin(Time.time * 6f) * 0.4f;
                sparkleTimer -= Time.deltaTime;
                if (sparkleTimer <= 0f)
                {
                    fx.EmitSparkle(transform.position + Vector3.back * 0.1f, 2);
                    sparkleTimer = 0.25f;
                }
            }
        }

        public void Collect(Transform cameraTransform)
        {
            if (Collected || !Revealed) return;
            Collected = true;
            GetComponent<Collider>().enabled = false;
            glint.intensity = 2f;
            flyFrom = transform.position;
            flyTo = cameraTransform;
            flyT = 0f;
            fx.EmitSparkle(transform.position, 30);
            OnCollected?.Invoke();
        }
    }
}
