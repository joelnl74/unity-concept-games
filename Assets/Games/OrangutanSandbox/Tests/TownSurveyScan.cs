using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    public partial class TownSurvey
    {
        const int Solid = 20, Leafy = 21;       // spare layers for copies of what is drawn
        const int SolidMask = 1 << Solid, LeafyMask = 1 << Leafy;
        static readonly string[] NotScenery = { "/Props/", "/People/", "/Chains/", "/Orangutan", "/GolfCart", "/Fx", "Gull", "NC_Far", "NC_Clouds", "NC_Grass", "NC_Craft", "NC_Pool", "Water", "Highlight", "Hud" };
        static readonly string[] InFront = { "StreetKit/Planters", "StreetKit/Bollards", "StreetKit/Lamps", "StreetKit/Trees", "StreetKit/Benches", "COL_Tree", "COL_Trunks", "BackLane", "Gardens", "HomeGardens", "Stand", "/Cart", "Barrel", "Rack",
            "Terrain", "Island", "NC_Tree", "NC_Cedar", "NC_Pine", "NC_Branch", "NC_Bunting", "NC_Home", "NC_Green", "NC_Plants", "NC_Stones", "NC_Edge", "NC_Wires", "Poles", "TrailSurface", "Promenade/", "Road" };

        readonly List<string> names = new List<string>();
        readonly Dictionary<string, int> ids = new Dictionary<string, int>();
        readonly Dictionary<Collider, int> idOf = new Dictionary<Collider, int>();
        readonly Dictionary<Collider, string> pathOf = new Dictionary<Collider, string>();
        readonly Dictionary<Collider, (int[] ends, string[] mats)> visOf = new Dictionary<Collider, (int[], string[])>();

        int Id(string s) { if (!ids.TryGetValue(s, out int i)) { ids[s] = i = names.Count; names.Add(s); } return i; }
        string PathC(Collider c) { if (!pathOf.TryGetValue(c, out var s)) pathOf[c] = s = PathOf(c.transform).Replace("Game/World/", ""); return s; }
        int IdOf(Collider c) { if (!idOf.TryGetValue(c, out int i)) idOf[c] = i = Id(PathC(c)); return i; }
        int VisId(RaycastHit h)
        {
            var (ends, mats) = visOf[h.collider];
            int k = 0;
            while (k < ends.Length - 1 && h.triangleIndex >= ends[k]) k++;
            return Id(PathC(h.collider) + "|" + mats[k]);
        }
        static bool IsLeaf(string m) => m.Contains("leaf") || m.Contains("pine_") || m.Contains("flower") || m.Contains("hydrangea");

        void CopyVisuals()
        {
            var root = new GameObject("SurveyVisuals").transform;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled))
            {
                string path = PathOf(r.transform);
                if (NotScenery.Any(path.Contains)) continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                if (mesh.name.StartsWith("Combined")) { Debug.LogError("combined " + path); continue; }
                var v = mesh.vertices;
                foreach (bool leaf in new[] { false, true })
                {
                    var tris = new List<int>();
                    var ends = new List<int>();
                    var mats = new List<string>();
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        string m = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)].name.Replace("OS_", "").Replace(" (Instance)", "");
                        if (IsLeaf(m) != leaf) continue;
                        tris.AddRange(mesh.GetIndices(s));
                        ends.Add(tris.Count / 3);
                        mats.Add(m);
                    }
                    if (tris.Count == 0) continue;
                    var copy = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v };
                    copy.SetTriangles(tris, 0);
                    var go = new GameObject("v") { layer = leaf ? Leafy : Solid };
                    go.transform.SetParent(root, false);
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    go.transform.localScale = r.transform.lossyScale;
                    var mc = go.AddComponent<MeshCollider>();
                    mc.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;     // keeps the order of the triangles
                    mc.sharedMesh = copy;
                    pathOf[mc] = path.Replace("Game/World/", "");
                    visOf[mc] = (ends.ToArray(), mats.ToArray());
                }
            }
            Physics.SyncTransforms();
        }

        readonly Dictionary<Collider, bool> skipOf = new Dictionary<Collider, bool>();
        bool Skip(Collider c) { if (!skipOf.TryGetValue(c, out bool b)) { string p = PathC(c) + "/"; skipOf[c] = b = InFront.Any(p.Contains); } return b; }

        bool Cast(Vector3 from, Vector3 dir, float far, int mask, bool all, out RaycastHit hit)
        {
            float gone = 0f;
            for (int i = 0; i < 12; i++)
            {
                if (!Physics.Raycast(from + dir * gone, dir, out hit, far - gone, mask, QueryTriggerInteraction.Ignore)) return false;
                hit.distance += gone;
                if (all || !Skip(hit.collider)) return true;
                gone = hit.distance + 0.005f;
            }
            hit = default;
            return false;
        }

        class Box { public string Name; public float X0, X1, Z0, Z1, Y0, Y1, Out; public bool All; }
        static Box B(string n, float x0, float x1, float z0, float z1, float y0, float y1, float o, bool all = false) => new Box { Name = n, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = y0, Y1 = y1, Out = o, All = all };

        static List<Box> Boxes()
        {
            var l = new List<Box>
            {
                B("Cafe", -46, -29, 9, 24, 0.14f, 8.5f, 4.5f), B("Books", -29, -13, 9.6f, 23.6f, 0.14f, 9.5f, 4.5f), B("Outfitter", -8, 9, 9, 25, 0.14f, 8.9f, 4.5f),
                B("Bakery", 9, 26, 9.8f, 23.8f, 0.14f, 10.1f, 4.5f), B("Boathouse", 31, 48, 9, 24, 0.14f, 8.7f, 4.5f),
                B("YardShed", 104.5f, 117.5f, 5.5f, 22.5f, 0.02f, 9.4f, 2.4f), B("TreehouseHouse", -38.8f, -33.6f, 95.7f, 101f, 14.55f, 19.45f, 1.6f),
                B("Bandstand", 71.6f, 77.4f, 27.9f, 33.7f, 0.2f, 5.6f, 1.5f, true), B("Kiosk", 7.15f, 9.85f, -9.3f, -7.4f, 0.14f, 4.4f, 1.3f, true),
            };
            float[] hx = { -52, -38, -22, -4, 14, 32, 52 }, hw = { 8, 9, 8, 9, 8, 9, 9 };
            for (int i = 0; i < 7; i++) l.Add(B("Home" + i, hx[i] - hw[i] / 2, hx[i] + hw[i] / 2, 37.5f, 44.5f, 0.3f, 4.75f + hw[i] * 0.36f + 0.8f, 2.4f));
            float[] bx = { -60, -30, 4, 38, 66 };
            for (int i = 0; i < 5; i++)
            {
                float z = 67 + i % 2 * 2;
                Physics.Raycast(new Vector3(bx[i] + 5.6f, 40, z - 4.3f), Vector3.down, out var h, 60, Layers.World);
                l.Add(B("BackHome" + i, bx[i] - 5, bx[i] + 5, z - 4, z + 4, h.point.y, h.point.y + 5 + 3.6f + 0.8f, 2.4f));
            }
            for (int i = 0; i < 3; i++) l.Add(B("GardenShed" + i, new[] { -46.6f, -12.5f, 23.4f }[i] - 1.1f, new[] { -46.6f, -12.5f, 23.4f }[i] + 1.1f, 45.45f, 47.35f, 0.19f, 3f, 1f, true));
            l.Add(B("ContainersLow", 99.1f, 118.9f, 42.0f, 44.4f, 0.02f, 5.0f, 1.5f, true));
            // the edge of the land and the docks, seen from the water
            l.Add(B("QuayWall", -76.5f, 92.5f, -10.55f, 0, -2.2f, 1.5f, 1.4f, true));
            l.Add(B("YardQuay", 93.2f, 121.65f, -8.95f, 45, -2.2f, 1.2f, 1.4f, true));
            int d = 0;
            foreach (float x in new[] { -40f, 2f, 44f }) l.Add(B("Dock" + d++, x - 1.5f, x + 1.5f, -37.5f, -10.5f, -2.2f, 0.9f, 1.2f, true));
            return l;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator B_Scan()
        {
            yield return StyleCapture.Load();
            Time.timeScale = 0f;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool wasBack = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;
            CopyVisuals();
            Debug.Log("[Town] visuals " + clock.ElapsedMilliseconds);
            Facades();
            Debug.Log("[Town] facades " + clock.ElapsedMilliseconds);
            FromAbove();
            Debug.Log("[Town] above " + clock.ElapsedMilliseconds);
            Trunks();
            Islands();
            Debug.Log("[Town] trunks, islands " + clock.ElapsedMilliseconds);
            RoofEdges();
            Debug.Log("[Town] roofs " + clock.ElapsedMilliseconds);
            Rooms();
            Debug.Log("[Town] rooms " + clock.ElapsedMilliseconds);
            Write("names.txt", string.Join("\n", names));
            Physics.queriesHitBackfaces = wasBack;
            Time.timeScale = 1f;
            Assert.Pass();
        }

        void Facades()
        {
            const float Du = 0.25f, Dv = 0.025f, In = 1.6f;
            var boxes = Boxes();
            var head = new StringBuilder("[");
            var near = new RaycastHit[32];
            using var bin = new BinaryWriter(File.Create(Path.Combine(StyleCapture.Folder, "scan.bin")));
            long at = 0;
            foreach (var b in boxes)
                for (int side = 0; side < 4; side++)
                {
                    if (b.Name == "QuayWall" && side != 0 || b.Name == "YardQuay" && (side == 1 || side == 2)) continue;
                    // 0 front (street), 1 back, 2 west, 3 east
                    Vector3 n = side == 0 ? Vector3.back : side == 1 ? Vector3.forward : side == 2 ? Vector3.left : Vector3.right;
                    Vector3 u = side < 2 ? Vector3.right : Vector3.forward;
                    float w = side < 2 ? b.X1 - b.X0 : b.Z1 - b.Z0;
                    Vector3 o = side == 0 ? new Vector3(b.X0, 0, b.Z0) : side == 1 ? new Vector3(b.X0, 0, b.Z1) : side == 2 ? new Vector3(b.X0, 0, b.Z0) : new Vector3(b.X1, 0, b.Z0);
                    int nu = Mathf.RoundToInt(w / Du), nv = Mathf.CeilToInt((b.Y1 - b.Y0) / Dv);
                    if (at > 0) head.Append(",\n");
                    head.Append("{\"name\":\"" + b.Name + "\",\"side\":" + side + ",\"nu\":" + nu + ",\"nv\":" + nv + ",\"du\":" + N(w / nu) + ",\"dv\":" + N(Dv) + ",\"y0\":" + N(b.Y0) + ",\"o\":[" + P(o) + "],\"u\":[" + P(u) + "],\"n\":[" + P(n) + "],\"at\":" + at + "}");
                    for (int i = 0; i < nu; i++)
                        for (int j = 0; j < nv; j++)
                        {
                            var wall = o + u * ((i + 0.5f) * w / nu) + Vector3.up * (b.Y0 + (j + 0.5f) * Dv);
                            var from = wall + n * b.Out;
                            float far = b.Out + In, dc = float.NaN, dv = float.NaN, da = float.NaN, ny = 0f, nn = 0f;
                            int flags = 0, idc = -1, idv = -1, ida = -1;
                            var covered = wall + n * 0.3f;
                            foreach (var q in boxes) if (q != b && !q.All && covered.x > q.X0 && covered.x < q.X1 && covered.z > q.Z0 && covered.z < q.Z1 && covered.y < q.Y1 - 0.06f && covered.y > q.Y0) flags |= 1;
                            if ((flags & 1) == 0)
                            {
                                if (Cast(from, -n, far, Layers.World, b.All, out var c))
                                {
                                    dc = b.Out - c.distance; idc = IdOf(c.collider); ny = c.normal.y; nn = Vector3.Dot(c.normal, n);
                                    if ((j & 3) == 0)
                                    {
                                        int k = Physics.RaycastNonAlloc(from, -n, near, c.distance + 0.06f, Layers.World, QueryTriggerInteraction.Ignore);
                                        for (int m = 0; m < k; m++) if (near[m].collider != c.collider && near[m].distance > c.distance - 0.001f) { flags |= 4; ida = IdOf(near[m].collider); }
                                    }
                                }
                                if ((j & 3) == 0)
                                {
                                    Physics.queriesHitBackfaces = true;
                                    if (Cast(from, -n, far, Layers.World, b.All, out var q) && (float.IsNaN(dc) || q.distance < b.Out - dc - 0.03f) && Vector3.Dot(q.normal, n) < 0.99f) flags |= 2;
                                    Physics.queriesHitBackfaces = false;
                                }
                                if (Cast(from, -n, far, SolidMask, b.All, out var v)) { dv = b.Out - v.distance; idv = VisId(v); }
                                if (Cast(from, -n, far, LeafyMask, b.All, out var f)) da = b.Out - f.distance;
                            }
                            bin.Write(dc); bin.Write(dv); bin.Write(da); bin.Write(ny); bin.Write(nn); bin.Write(flags); bin.Write(idc); bin.Write(idv); bin.Write(ida);
                            at++;
                        }
                }
            Write("scan.json", head + "]");
        }

        void FromAbove()
        {
            const float X0 = -99, Z0 = -46, Step = 0.25f;
            int nx = 890, nz = 666;
            using var bin = new BinaryWriter(File.Create(Path.Combine(StyleCapture.Folder, "above.bin")));
            for (int k = 0; k < nz; k++)
                for (int i = 0; i < nx; i++)
                {
                    var from = new Vector3(X0 + (i + 0.5f) * Step, 60f, Z0 + (k + 0.5f) * Step);
                    float c = float.NaN, v = float.NaN, ny = 0f;
                    int ic = -1, iv = -1;
                    if (Physics.Raycast(from, Vector3.down, out var h, 80f, Layers.World, QueryTriggerInteraction.Ignore)) { c = h.point.y; ic = IdOf(h.collider); ny = h.normal.y; }
                    if (Physics.Raycast(from, Vector3.down, out h, 80f, SolidMask, QueryTriggerInteraction.Ignore)) { v = h.point.y; iv = VisId(h); }
                    bin.Write(c); bin.Write(v); bin.Write(ny); bin.Write(ic); bin.Write(iv);
                }
            Write("above.json", "{\"x0\":" + N(X0) + ",\"z0\":" + N(Z0) + ",\"step\":0.25,\"nx\":" + nx + ",\"nz\":" + nz + "}");
        }

        /// <summary>Everything round and upright: how thick at each height, for the hands and for the eye.</summary>
        void Trunks()
        {
            var sb = new StringBuilder("name,x,z,y,height above foot,collision radius,seen radius,normal y\n");
            void Radial(string name, float x, float z, float y0, float top, Collider c, float step)
            {
                for (float y = y0 + 0.1f; y < top + 0.3f; y += step)
                {
                    float rc = 0f, rv = 0f, ny = 0f;
                    int nc = 0, nv = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f + 0.2f;
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var ray = new Ray(new Vector3(x, y, z) + d * 2.6f, -d);
                        if (c.Raycast(ray, out var h, 2.6f)) { rc += 2.6f - h.distance; ny += h.normal.y; nc++; }
                        ray.origin = new Vector3(x, y, z) + d * 1.1f;
                        if (Physics.Raycast(ray, out h, 1.1f, SolidMask)) { rv += 1.1f - h.distance; nv++; }
                    }
                    sb.AppendLine(name + "," + N(x) + "," + N(z) + "," + N(y) + "," + N(y - y0) + "," + (nc == 0 ? "" : N(rc / nc)) + "," + (nv < 4 ? "" : N(rv / nv)) + "," + (nc == 0 ? "" : N(ny / nc)));
                }
            }
            foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.enabled))
            {
                if (c.name == "COL_Trunks" || c.name == "COL_TreeTrunks")
                    foreach (var p in Pieces(c)) Radial(c.name, p.bounds.center.x, p.bounds.center.z, p.bounds.min.y, p.bounds.max.y, c, 0.5f);
                else if (c.name.StartsWith("COL_Street_Lamp")) Radial(c.name, c.transform.position.x, c.transform.position.z, 0f, 5.2f, c, 0.25f);
                else if (c.name.StartsWith("COL_Street_Tree")) Radial(c.name, c.transform.position.x, c.transform.position.z, 0f, 4f, c, 0.25f);
                else if (c.name == "COL_TreehouseHouse") Radial("Treehouse trunk", -36f, 98f, 10.4f, 21.3f, c, 0.25f);
                else if (c.name == "Poles") foreach (var x in new[] { -47f, -14.5f, 20f, 52.5f }) Radial("Pole", x, 61f, 0f, 7.6f, c, 0.25f);
            }
            Write("trunks.csv", sb.ToString().Replace("\r", ""));
        }

        struct Piece { public Bounds bounds; public int tris; public float floor, slope, wall, over; public string mat; }

        /// <summary>The separate things inside one collider: triangles that share corners, then pieces that overlap.</summary>
        static List<Piece> Pieces(MeshCollider c, bool merge = true)
        {
            var mesh = c.sharedMesh;
            var v = mesh.vertices;
            var parent = new Dictionary<Vector3Int, int>();
            var root = new List<int>();
            int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            var node = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = c.transform.TransformPoint(v[i]);
                var key = Vector3Int.RoundToInt(v[i] * 1000f);
                if (!parent.TryGetValue(key, out int k)) { parent[key] = k = root.Count; root.Add(k); }
                node[i] = k;
            }
            var tris = new List<(int a, int b, int c, int s)>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetIndices(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    tris.Add((t[i], t[i + 1], t[i + 2], s));
                    int a = Find(node[t[i]]); root[Find(node[t[i + 1]])] = a; root[Find(node[t[i + 2]])] = a;
                }
            }
            var r = c.GetComponent<Renderer>();
            var map = new Dictionary<int, Piece>();
            var mats = new Dictionary<int, Dictionary<int, float>>();
            foreach (var t in tris)
            {
                int k = Find(node[t.a]);
                if (!map.TryGetValue(k, out var p)) { p = new Piece { bounds = new Bounds(v[t.a], Vector3.zero) }; mats[k] = new Dictionary<int, float>(); }
                p.bounds.Encapsulate(v[t.a]); p.bounds.Encapsulate(v[t.b]); p.bounds.Encapsulate(v[t.c]);
                var n = Vector3.Cross(v[t.b] - v[t.a], v[t.c] - v[t.a]);
                float area = n.magnitude * 0.5f;
                float ny = area < 1e-9f ? 0f : n.y / (2f * area);
                if (ny > 0.7f) p.floor += area; else if (ny > 0.3f) p.slope += area; else if (ny > -0.3f) p.wall += area; else p.over += area;
                p.tris++;
                map[k] = p;
                mats[k].TryGetValue(t.s, out float m); mats[k][t.s] = m + area;
            }
            var list = new List<Piece>();
            foreach (var kv in map)
            {
                var p = kv.Value;
                int s = mats[kv.Key].OrderByDescending(m => m.Value).First().Key;
                p.mat = r != null && s < r.sharedMaterials.Length && r.sharedMaterials[s] != null ? r.sharedMaterials[s].name.Replace("OS_", "").Replace(" (Instance)", "") : "-";
                list.Add(p);
            }
            if (!merge || list.Count > 3000) return list;
            for (bool again = true; again;)
            {
                again = false;
                for (int i = 0; i < list.Count; i++)
                    for (int j = list.Count - 1; j > i; j--)
                    {
                        var a = list[i]; var b = list[j];
                        var big = a.bounds; big.Expand(0.02f);
                        if (!big.Intersects(b.bounds)) continue;
                        if (b.wall + b.floor > a.wall + a.floor) a.mat = b.mat + "+" + a.mat.Split('+')[0];
                        else if (!a.mat.Contains(b.mat) && a.mat.Length < 40) a.mat += "+" + b.mat;
                        a.bounds.Encapsulate(b.bounds); a.tris += b.tris; a.floor += b.floor; a.slope += b.slope; a.wall += b.wall; a.over += b.over;
                        list[i] = a; list.RemoveAt(j); again = true;
                    }
            }
            return list;
        }

        void Islands()
        {
            var sb = new StringBuilder("collider,x,y,z,size x,size y,size z,tris,floor m2,slope m2,wall m2,overhang m2,materials\n");
            foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.enabled && c.gameObject.layer == 0).OrderBy(c => PathC(c)))
            {
                string p = PathC(c);
                if (p.StartsWith("Terrain") || p.Contains("COL_Trunks") || p.Contains("Seabed") || p.Contains("Promenade") && !p.Contains("Things") || p.Contains("Island")) continue;
                foreach (var q in Pieces(c)) sb.AppendLine(p + "," + P(q.bounds.center) + "," + P(q.bounds.size) + "," + q.tris + "," + N(q.floor) + "," + N(q.slope) + "," + N(q.wall) + "," + N(q.over) + "," + q.mat);
            }
            Write("islands.csv", sb.ToString().Replace("\r", ""));
        }

        static bool RestsOn(Vector3 p, Vector3 n, BodySize s)
        {
            var low = p + Vector3.up * (s.Radius / n.y + 0.02f);
            return !Physics.CheckCapsule(low, low + Vector3.up * (s.Height - 2f * s.Radius), s.Radius, Layers.World, QueryTriggerInteraction.Ignore);
        }

        static string Who(Vector3 feet, BodySize s, TownSurvey t)
        {
            var hits = Physics.OverlapCapsule(feet + Vector3.up * (s.Radius + 0.06f), feet + Vector3.up * (s.Height - s.Radius + 0.06f), s.Radius, Layers.World, QueryTriggerInteraction.Ignore);
            return string.Join("+", hits.Select(t.PathC).Distinct());
        }

        void RoofEdges()
        {
            var body = SandboxGame.Instance.Ape.Size;
            var sb = new StringBuilder("building,side,along,x,z,lip out,lip y,floor y,parapet above floor,stand in from lip,slope normal y,stands,way up blocked by,way over blocked by,first spot blocked by,LandingQuery.Above,LandingQuery.Stand\n");
            foreach (var b in Boxes().Where(b => !b.Name.StartsWith("Quay") && !b.Name.StartsWith("Yard" + "Quay") && !b.Name.StartsWith("Dock")))
                for (int side = 0; side < 4; side++)
                {
                    Vector3 n = side == 0 ? Vector3.back : side == 1 ? Vector3.forward : side == 2 ? Vector3.left : Vector3.right;
                    Vector3 u = side < 2 ? Vector3.right : Vector3.forward;
                    float w = side < 2 ? b.X1 - b.X0 : b.Z1 - b.Z0;
                    Vector3 o = side == 0 ? new Vector3(b.X0, 0, b.Z0) : side == 1 ? new Vector3(b.X0, 0, b.Z1) : side == 2 ? new Vector3(b.X0, 0, b.Z0) : new Vector3(b.X1, 0, b.Z0);
                    float high = b.Y1 + 0.05f, low = b.Name.StartsWith("Home") || b.Name.StartsWith("BackHome") ? b.Y1 - 5.2f : b.Name == "YardShed" ? 5.8f : b.Name == "Bandstand" ? 3.2f : b.All ? b.Y0 + 1f : b.Y1 - 1.8f;
                    for (float a = 0.35f; a < w - 0.3f; a += 0.25f)
                    {
                        var foot = o + u * a;
                        // the outermost thing at roof height, from outside in; high things over the roof (frames, beams) do not count
                        float lipOut = float.NaN, lipY = 0f, normalY = 0f;
                        Physics.queriesHitBackfaces = false;
                        for (float s = 1.2f; s > -1.5f; s -= 0.02f)
                            if (Physics.Raycast(new Vector3(foot.x, high, foot.z) + n * s, Vector3.down, out var h, high - low, Layers.World, QueryTriggerInteraction.Ignore) && (b.All || !Skip(h.collider))) { lipOut = s; lipY = h.point.y; break; }
                        if (float.IsNaN(lipOut)) { sb.AppendLine(b.Name + "," + side + "," + N(a) + "," + N(foot.x) + "," + N(foot.z) + ",,,,,,,no edge,,,,"); continue; }
                        float top = lipY, stand = float.NaN, floor = 0f;
                        string first = "";
                        bool query = false;
                        for (float s = 0f; s < 3f; s += 0.05f)
                        {
                            var p = new Vector3(foot.x, high, foot.z) + n * (lipOut - s);
                            if (!Physics.Raycast(p, Vector3.down, out var h, high - low + 0.5f, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                            if (h.normal.y >= 0.7f && s >= 0.12f)
                            {
                                var spot = LandingQuery.Stand(p, -n, high - low + 0.5f, body);
                                if (spot.IsFree || RestsOn(h.point, h.normal, body)) { stand = s; floor = h.point.y; normalY = h.normal.y; query = spot.IsFree; break; }
                                if (first == "" && s > 0.5f && h.point.y < top - 0.2f || first == "" && s > 0.9f) first = Who(h.point, body, this);
                            }
                            top = Mathf.Max(top, h.point.y);
                        }
                        // the body beside the wall, up past the lip, then over it
                        float r = body.Radius, outside = lipOut + r + 0.04f;
                        for (float y = lipY - 1.2f; y < lipY; y += 0.1f)
                            if (Physics.Raycast(new Vector3(foot.x, y, foot.z) + n * (lipOut + 1.2f), -n, out var h, 1.2f, Layers.World, QueryTriggerInteraction.Ignore) && (b.All || !Skip(h.collider))) outside = Mathf.Max(outside, lipOut + 1.2f - h.distance + r + 0.04f);
                        var start = new Vector3(foot.x, lipY - 1.9f, foot.z) + n * outside;
                        Vector3 lowC = start + Vector3.up * r, highC = start + Vector3.up * (body.Height - r);
                        string up = "", over = "";
                        if (Physics.CapsuleCast(lowC, highC, r, Vector3.up, out var block, 1.9f + top - lipY + 0.12f, Layers.World, QueryTriggerInteraction.Ignore)) up = PathC(block.collider) + "@" + N(block.point.y);
                        if (!float.IsNaN(stand))
                        {
                            var lift = Vector3.up * (1.9f + top - lipY + 0.1f);
                            if (Physics.CapsuleCast(lowC + lift, highC + lift, r, -n, out block, stand + outside - lipOut, Layers.World, QueryTriggerInteraction.Ignore)) over = PathC(block.collider) + "@" + N(block.point.y);
                        }
                        bool above = LandingQuery.Above(new Vector3(foot.x, lipY, foot.z) + n * lipOut, -n, body, out _);
                        sb.AppendLine(b.Name + "," + side + "," + N(a) + "," + N(foot.x) + "," + N(foot.z) + "," + N(lipOut) + "," + N(lipY) + "," + (float.IsNaN(stand) ? "" : N(floor)) + "," + (float.IsNaN(stand) ? "" : N(top - floor)) + "," + (float.IsNaN(stand) ? "" : N(stand)) + "," + N(normalY) + "," + !float.IsNaN(stand) + "," + up + "," + over + "," + first + "," + above + "," + query);
                    }
                }
            Write("roofs.csv", sb.ToString().Replace("\r", ""));
        }

        /// <summary>Where a body fits, on a grid through the lower town, and where it has something beside it to climb.</summary>
        void Rooms()
        {
            const float X0 = -98, Z0 = -14, Y0 = -2.75f, Step = 1f / 3f, Up = 0.5f;
            int nx = 663, nz = 231, ny = 34;
            var bytes = new byte[nx * nz * ny];
            const float R = 0.29f, H = 1.0f;
            for (int j = 0; j < ny; j++)
                for (int k = 0; k < nz; k++)
                    for (int i = 0; i < nx; i++)
                    {
                        var p = new Vector3(X0 + i * Step, Y0 + j * Up, Z0 + k * Step);
                        Vector3 a = p + Vector3.up * R, b = p + Vector3.up * (H - R);
                        if (Physics.CheckCapsule(a, b, R, Layers.World | 1 << Layers.PlayArea, QueryTriggerInteraction.Ignore)) continue;
                        byte v = 1;
                        if (Physics.CheckBox(p + Vector3.up * 0.5f, new Vector3(R + 0.35f, 0.3f, R + 0.35f), Quaternion.identity, Layers.World, QueryTriggerInteraction.Ignore)) v |= 2;
                        if (Physics.CheckBox(p + Vector3.up * 0.5f, new Vector3(R + 0.5f, 0.45f, R + 0.5f), Quaternion.identity, 1 << Layers.PlayArea, QueryTriggerInteraction.Ignore)) v |= 8;
                        if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var h, 0.85f, Layers.World, QueryTriggerInteraction.Ignore) && h.normal.y > 0.7f) v |= 4;
                        bytes[(j * nz + k) * nx + i] = v;
                    }
            File.WriteAllBytes(Path.Combine(StyleCapture.Folder, "rooms.bin"), bytes);
        }
    }
}
