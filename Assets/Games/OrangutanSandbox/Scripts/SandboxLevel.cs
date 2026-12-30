using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A hold the orangutan can hang from. Placed by hand in the Blender file as GRAB_* empties.</summary>
    public class Grip
    {
        public string Name;
        public Vector3 Position;
        public bool Ledge => Name.StartsWith("cornice");      // leads up to a roof, not onwards along the street
    }

    /// <summary>Physics layers used by this game. They are unnamed in the project's tag settings on purpose.</summary>
    public static class Layers
    {
        public const int Ape = 2;       // built-in "Ignore Raycast"
        public const int Cart = 8, Prop = 9, Person = 10;
        public const int World = 1 << 0;
        public const int Everything = World | (1 << Cart) | (1 << Prop) | (1 << Person);
    }

    /// <summary>
    /// Loads the block made in Blender, gives it collision, and reads its markers: holds, the cart loop,
    /// spawn points, props and townspeople. See Docs/OrangutanSandbox/README.md for the naming rules.
    /// </summary>
    public class SandboxLevel : MonoBehaviour
    {
        const string Models = "OrangutanSandbox/Models/";

        public readonly List<Grip> Grips = new List<Grip>();
        public readonly List<PropItem> Props = new List<PropItem>();
        public readonly List<Townsperson> People = new List<Townsperson>();
        public LoopPath Loop { get; private set; }
        public Material PuffMaterial { get; private set; }

        readonly Dictionary<string, Vector3> marks = new Dictionary<string, Vector3>();
        readonly List<(string type, Vector3 pos)> propSpawns = new List<(string, Vector3)>();
        readonly List<(string type, Vector3 pos)> npcSpawns = new List<(string, Vector3)>();
        Material water;
        GameObject propLibrary;

        /// <summary>Part name without the .001 suffix Blender adds when two models use the same name.</summary>
        public static string BaseName(Transform t) { int i = t.name.IndexOf('.'); return i < 0 ? t.name : t.name.Substring(0, i); }

        /// <summary>Joins a character's separate parts so that arms follow the torso, forearms the upper arms and so on.</summary>
        public static void Rig(Transform root)
        {
            var parts = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>()) parts[BaseName(t)] = t;
            foreach (var p in parts)
            {
                string n = p.Key;
                string up = n == "Head" || n.StartsWith("Arm") || n.StartsWith("UpperArm") ? "Torso"
                    : n.StartsWith("Forearm") ? "UpperArm" + n.Substring(7) : n.StartsWith("Shin") ? "Thigh" + n.Substring(4) : null;
                if (up != null && parts.TryGetValue(up, out var parent)) p.Value.SetParent(parent, true);
            }
        }

        public static GameObject LoadModel(string name) => Resources.Load<GameObject>(Models + name);
        public Vector3 Mark(string name) => marks.TryGetValue(name, out var p) ? p : Vector3.zero;

        public void Build()
        {
            var level = Instantiate(LoadModel("Level"), transform);
            level.name = "Level";
            // Blender X (east) and Y (north) become Unity X and Z
            level.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

            var loop = new SortedDictionary<string, Vector3>(System.StringComparer.Ordinal);
            foreach (var t in level.GetComponentsInChildren<Transform>())
            {
                string n = t.name;
                if (n.StartsWith("GRAB_")) Grips.Add(new Grip { Name = n.Substring(5), Position = t.position });
                else if (n.StartsWith("LOOP_")) loop[n] = t.position;
                else if (n.StartsWith("MARK_")) marks[n.Substring(5)] = t.position;
                else if (n.StartsWith("PROP_")) propSpawns.Add((n.Split('_')[1], t.position));
                else if (n.StartsWith("NPC_")) npcSpawns.Add((n.Split('_')[1], t.position));
            }
            Loop = new LoopPath(new List<Vector3>(loop.Values));

            foreach (var mf in level.GetComponentsInChildren<MeshFilter>())
            {
                string n = mf.name;
                var r = mf.GetComponent<MeshRenderer>();
                if (!n.StartsWith("NC_"))
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                if (n.StartsWith("COL_")) r.enabled = false;
                if (n == "NC_Clouds" || n == "NC_Backdrop" || n == "NC_Water" || n == "ShopGlass")
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (n == "NC_Clouds") PuffMaterial = r.sharedMaterial;
                if (n == "NC_Water") { water = r.material; water.SetFloat("_Smoothness", 0.3f); }
            }
        }

        public void Populate(SandboxGame game)
        {
            propLibrary = LoadModel("Props");
            foreach (var s in propSpawns)
            {
                var item = SpawnProp(s.type, s.pos, Quaternion.Euler(0f, s.type == "Chair" ? Random.Range(-25f, 25f) + 90f * Mathf.Sign(s.pos.x * 7.3f % 1f) : Random.Range(0f, 360f), 0f));
                if (item != null) Props.Add(item);
            }
            Props.Add(SpawnProp("LeafBlower", Mark("blower"), Quaternion.Euler(0f, 40f, 0f)));

            var people = LoadModel("People");
            foreach (var s in npcSpawns)
            {
                var src = people.transform.Find(s.type);
                if (src == null) continue;
                var go = Instantiate(src.gameObject, transform);
                go.name = s.type;
                go.transform.SetPositionAndRotation(s.pos, Quaternion.identity);
                var p = go.AddComponent<Townsperson>();
                p.Init(game);
                People.Add(p);
            }
        }

        PropItem SpawnProp(string type, Vector3 pos, Quaternion rot)
        {
            var src = propLibrary.transform.Find(type);
            if (src == null) { Debug.LogWarning("[OrangutanSandbox] No prop model called " + type); return null; }
            var go = Instantiate(src.gameObject, transform);
            go.name = type;
            go.transform.SetPositionAndRotation(pos, rot);
            var item = go.AddComponent<PropItem>();
            item.Init(type);
            return item;
        }

        void Update()
        {
            if (water == null) return;
            var o = new Vector2(Time.time * 0.006f, Mathf.Sin(Time.time * 0.25f) * 0.02f);
            water.mainTextureOffset = o;
        }
    }

    /// <summary>The closed centre line the golf cart follows when nobody is driving.</summary>
    public class LoopPath
    {
        readonly List<Vector3> pts;
        readonly List<float> dist = new List<float>();
        public float Length { get; }

        public LoopPath(List<Vector3> points)
        {
            pts = points;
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
    }
}
