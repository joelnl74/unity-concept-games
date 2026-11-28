using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    public enum FindShape { Ring, Watch, Soldier, Pipe, Letter, Spoon, Egg, Key, Penny, Harmonica, Spectacles, Locket }

    /// <summary>
    /// Something lost down a chimney. Buried inside the soot; once the cubes above it are gone it glints
    /// and you can grab it with the brush (click it within reach).
    /// </summary>
    public class FindItem : MonoBehaviour
    {
        public string Title;
        public int Value;
        public FindShape Shape;
        public Chimney Chimney;
        public Vector3Int Cell;
        public bool Collected { get; private set; }
        public bool Exposed { get; private set; }

        Transform model;
        float sparkleTimer;
        float flyT = -1f;
        Vector3 flyFrom;
        Transform flyTo;

        public void Init(string title, int value, FindShape shape, Chimney chimney, Vector3Int cell, Vector3 pos)
        {
            Title = title; Value = value; Shape = shape; Chimney = chimney; Cell = cell;
            transform.position = pos;
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            BuildModel();
            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.1f;
        }

        static Material Metal(Color c, float glow)
        {
            var m = GameAssets.Emissive(c, c * glow);
            ConceptGames.ConceptLook.SetSurface(m, 0.85f, 0.9f);
            return m;
        }

        void BuildModel()
        {
            var gold = Metal(new Color(1f, 0.78f, 0.3f), 0.35f);
            var silver = Metal(new Color(0.85f, 0.87f, 0.9f), 0.2f);
            var brass = Metal(new Color(0.85f, 0.65f, 0.3f), 0.25f);
            var copper = Metal(new Color(0.8f, 0.45f, 0.25f), 0.2f);
            var paper = GameAssets.Emissive(new Color(0.95f, 0.9f, 0.75f), new Color(0.2f, 0.18f, 0.12f));
            var red = GameAssets.Emissive(new Color(0.8f, 0.15f, 0.12f), new Color(0.2f, 0.03f, 0.02f));
            var t = model;
            switch (Shape)
            {
                case FindShape.Ring:
                {
                    var r = new GameObject("Ring");
                    r.transform.SetParent(t, false);
                    r.AddComponent<MeshFilter>().sharedMesh = Make.Torus(0.05f, 0.015f);
                    r.AddComponent<MeshRenderer>().sharedMaterial = gold;
                    Make.Prim(PrimitiveType.Sphere, "Gem", t, new Vector3(0, 0.065f, 0), Vector3.one * 0.03f, red);
                    break;
                }
                case FindShape.Spectacles:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var r = new GameObject("Lens");
                        r.transform.SetParent(t, false);
                        r.transform.localPosition = new Vector3(i * 0.045f, 0, 0);
                        r.AddComponent<MeshFilter>().sharedMesh = Make.Torus(0.035f, 0.006f);
                        r.AddComponent<MeshRenderer>().sharedMaterial = silver;
                    }
                    break;
                case FindShape.Watch:
                    Make.Prim(PrimitiveType.Cylinder, "Watch", t, Vector3.zero, new Vector3(0.11f, 0.012f, 0.11f), silver).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Make.Prim(PrimitiveType.Sphere, "Crown", t, new Vector3(0, 0.065f, 0), Vector3.one * 0.022f, gold);
                    break;
                case FindShape.Penny:
                    Make.Prim(PrimitiveType.Cylinder, "Penny", t, Vector3.zero, new Vector3(0.08f, 0.006f, 0.08f), copper).transform.localRotation = Quaternion.Euler(70, 0, 0);
                    break;
                case FindShape.Locket:
                    Make.Prim(PrimitiveType.Sphere, "Locket", t, Vector3.zero, new Vector3(0.09f, 0.11f, 0.04f), gold);
                    Make.Prim(PrimitiveType.Sphere, "Gem", t, new Vector3(0, 0, -0.02f), Vector3.one * 0.03f, red);
                    break;
                case FindShape.Soldier:
                    Make.Prim(PrimitiveType.Capsule, "Body", t, Vector3.zero, new Vector3(0.04f, 0.05f, 0.04f), red);
                    Make.Prim(PrimitiveType.Cylinder, "Hat", t, new Vector3(0, 0.07f, 0), new Vector3(0.035f, 0.025f, 0.035f), Metal(new Color(0.1f, 0.1f, 0.12f), 0.05f));
                    break;
                case FindShape.Pipe:
                    Make.Prim(PrimitiveType.Cylinder, "Stem", t, Vector3.zero, new Vector3(0.015f, 0.07f, 0.015f), paper).transform.localRotation = Quaternion.Euler(0, 0, 80);
                    Make.Prim(PrimitiveType.Cylinder, "Bowl", t, new Vector3(0.07f, 0.02f, 0), new Vector3(0.04f, 0.03f, 0.04f), paper);
                    break;
                case FindShape.Letter:
                    Make.Prim(PrimitiveType.Cube, "Letter", t, Vector3.zero, new Vector3(0.14f, 0.09f, 0.005f), paper).transform.localRotation = Quaternion.Euler(10, 20, 5);
                    Make.Prim(PrimitiveType.Sphere, "Seal", t, new Vector3(0, 0, -0.006f), new Vector3(0.025f, 0.025f, 0.006f), red);
                    break;
                case FindShape.Spoon:
                    Make.Prim(PrimitiveType.Cube, "Handle", t, Vector3.zero, new Vector3(0.14f, 0.012f, 0.01f), silver);
                    Make.Prim(PrimitiveType.Sphere, "Bowl", t, new Vector3(0.08f, 0, 0), new Vector3(0.045f, 0.014f, 0.035f), silver);
                    break;
                case FindShape.Egg:
                    Make.Prim(PrimitiveType.Sphere, "Egg", t, Vector3.zero, new Vector3(0.055f, 0.07f, 0.055f),
                        GameAssets.Emissive(new Color(0.65f, 0.8f, 0.85f), new Color(0.1f, 0.14f, 0.16f)));
                    break;
                case FindShape.Key:
                    Make.Prim(PrimitiveType.Cube, "Shaft", t, Vector3.zero, new Vector3(0.12f, 0.014f, 0.01f), brass);
                    var bow = new GameObject("Bow");
                    bow.transform.SetParent(t, false);
                    bow.transform.localPosition = new Vector3(-0.07f, 0, 0);
                    bow.AddComponent<MeshFilter>().sharedMesh = Make.Torus(0.025f, 0.008f);
                    bow.AddComponent<MeshRenderer>().sharedMaterial = brass;
                    Make.Prim(PrimitiveType.Cube, "Bit", t, new Vector3(0.05f, -0.015f, 0), new Vector3(0.02f, 0.025f, 0.01f), brass);
                    break;
                case FindShape.Harmonica:
                    Make.Prim(PrimitiveType.Cube, "Body", t, Vector3.zero, new Vector3(0.12f, 0.03f, 0.03f), silver);
                    break;
            }
        }

        void Update()
        {
            if (Collected)
            {
                if (flyT >= 0f && flyTo != null)
                {
                    flyT += Time.deltaTime * 1.8f;
                    float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(flyT), 3f);
                    transform.position = Vector3.Lerp(flyFrom, flyTo.position + flyTo.forward * 0.5f - flyTo.up * 0.1f, e);
                    model.Rotate(0f, 720f * Time.deltaTime, 0f, Space.Self);
                    if (flyT >= 1f) gameObject.SetActive(false);
                }
                return;
            }
            model.localRotation = Quaternion.Euler(-60f, Time.time * 40f, 0f);
            Exposed = Chimney.IsExposed(Cell);
            if (Exposed)
            {
                sparkleTimer -= Time.deltaTime;
                if (sparkleTimer <= 0f)
                {
                    RooftopsGame.Instance?.FX.Sparkle(transform.position + Vector3.up * 0.06f, 2);
                    sparkleTimer = 0.3f;
                }
            }
        }

        public void Collect(Transform toward)
        {
            if (Collected) return;
            Collected = true;
            GetComponent<Collider>().enabled = false;
            flyFrom = transform.position;
            flyTo = toward;
            flyT = 0f;
        }
    }
}
