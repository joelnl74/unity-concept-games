using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>
    /// Geometry of the terrace. Houses run along +x, the street is on the -z side.
    /// The front roof slope goes from the ridge (z 0, y 10) down to the eaves (z -4, y 7): 3 up for every 4 across.
    /// "s" is the distance down the slope from the ridge (0 at the ridge, 5 at the eaves).
    /// </summary>
    public static class RoofGeo
    {
        public const int Houses = 6;
        public const float HouseW = 7f, HalfDepth = 4f, EavesY = 7f, RidgeY = 10f;
        public const float SlopeLen = 5f, Overhang = 0.4f;
        public const float StackHalf = 0.75f, FlueHalf = 0.45f, StackTop = 10.95f, StackBase = 9.2f;
        public static readonly Vector3 DownFront = new Vector3(0f, -0.6f, -0.8f);
        public static readonly Vector3 NormalFront = new Vector3(0f, 0.8f, -0.6f);
        public static readonly Vector3 DownBack = new Vector3(0f, -0.6f, 0.8f);
        public static readonly Vector3 NormalBack = new Vector3(0f, 0.8f, 0.6f);

        public static float HouseCentre(int i) => HouseW * i + HouseW * 0.5f;
        public static Vector3 FrontPoint(float x, float s) => new Vector3(x, RidgeY - 0.6f * s, -0.8f * s);
        public static Vector3 BackPoint(float x, float s) => new Vector3(x, RidgeY - 0.6f * s, 0.8f * s);
        public static float FrontS(Vector3 p) => -p.z / 0.8f;
        public static float Length => HouseW * Houses;
    }

    /// <summary>The scaffold's sell hopper: press E here to empty your sack for coins.</summary>
    public class SellHopper : MonoBehaviour { }

    /// <summary>The soot merchant's cart in the street. Downpipes above it drop bags straight into it.</summary>
    public class MerchantCart : MonoBehaviour
    {
        public int ColMin, ColMax;
        public float CentreX;
        public float BedY = 1.05f;
        public bool Active => gameObject.activeSelf;
        Transform pile;
        float filled, bounce;

        public void Init(Transform pileT) { pile = pileT; SetPile(); }

        public void Receive(float units)
        {
            filled += units;
            bounce = 1f;
            SetPile();
        }

        void SetPile()
        {
            float k = Mathf.Clamp01(filled / 2000f);
            pile.localScale = new Vector3(Mathf.Lerp(0.6f, 1.8f, k), Mathf.Lerp(0.05f, 0.7f, k), Mathf.Lerp(0.4f, 0.95f, k));
        }

        void Update()
        {
            if (bounce <= 0f) return;
            bounce = Mathf.Max(0f, bounce - Time.deltaTime * 4f);
            pile.localPosition = new Vector3(0f, 1.05f + Mathf.Sin(bounce * Mathf.PI) * 0.05f, 0f);
        }
    }

    /// <summary>Builds the street, the six terraced houses, their roofs and chimney stacks, the scaffold and the carts.</summary>
    public class RoofWorld : MonoBehaviour
    {
        public readonly List<Chimney> Chimneys = new List<Chimney>();
        public readonly List<MerchantCart> Carts = new List<MerchantCart>();
        public Vector3 SpawnPoint = new Vector3(-2.6f, 8.6f, -2.6f);
        public float SpawnYaw = 90f;
        public Transform Hopper;
        public Material[] TierMats;

        public static int ChimneyCol(int i) => Mathf.RoundToInt(RoofGeo.HouseCentre(i) / SootLine.Cell);

        static readonly string[] Addresses =
        {
            "No. 1  Mrs Hobb", "No. 3  The Pickerings", "No. 5  Old Mr Grout",
            "No. 7  The Vicarage", "No. 9  Captain Rook", "No. 11  Lady Ashworth"
        };
        static readonly int[] Depths = { 24, 32, 40, 48, 56, 64 };
        static readonly int[] Contracts = { 0, 60, 200, 500, 1200, 3000 };
        static readonly float[] ValueMults = { 1f, 1.3f, 1.7f, 2.2f, 2.8f, 3.5f };
        static readonly float[] Hardness = { 0f, 0.03f, 0.06f, 0.1f, 0.14f, 0.18f };
        [NoAutoStaticsCleanup]
        static readonly (string, int, FindShape)[][] Finds =
        {
            new[] { ("Tin soldier", 40, FindShape.Soldier), ("Penny from 1890", 25, FindShape.Penny) },
            new[] { ("Clay pipe", 60, FindShape.Pipe), ("Unsent love letter", 80, FindShape.Letter) },
            new[] { ("Silver spoon", 120, FindShape.Spoon), ("Brass key", 150, FindShape.Key) },
            new[] { ("Pocket watch", 260, FindShape.Watch), ("Harmonica", 200, FindShape.Harmonica) },
            new[] { ("Reading spectacles", 350, FindShape.Spectacles), ("Fossilised egg", 400, FindShape.Egg) },
            new[] { ("Gold locket", 700, FindShape.Locket), ("Grandma's ring", 1000, FindShape.Ring) },
        };

        Material brick, flueBrick, roofMat, wood, iron, stone, cobble, glowLamp, warmWindow, darkWindow, ridgeMat;

        public void Build(int seed)
        {
            var rnd = new System.Random(seed);
            brick = GameAssets.Lit(new Color(0.92f, 0.86f, 0.84f), "brick", 1, 1, 0.08f);
            flueBrick = GameAssets.Lit(new Color(0.55f, 0.5f, 0.48f), "brick_flue", 1, 1, 0.05f);
            roofMat = GameAssets.Lit(new Color(0.78f, 0.82f, 0.95f), "roof_tiles", 1, 1, 0.3f);
            ridgeMat = GameAssets.Lit(new Color(0.42f, 0.3f, 0.26f), null, 1, 1, 0.2f);
            wood = GameAssets.Lit(new Color(0.85f, 0.78f, 0.7f), "wood", 1, 1, 0.2f);
            iron = GameAssets.Lit(new Color(0.12f, 0.12f, 0.13f), null, 1, 1, 0.4f, 0.6f);
            stone = GameAssets.Lit(new Color(0.55f, 0.55f, 0.58f), "cobbles", 1, 1, 0.1f);
            cobble = GameAssets.Lit(new Color(0.7f, 0.7f, 0.8f), "cobbles", 1, 1, 0.4f);
            glowLamp = GameAssets.Emissive(new Color(1f, 0.9f, 0.7f), new Color(1f, 0.75f, 0.4f) * 3.5f);
            warmWindow = GameAssets.Emissive(Color.white, new Color(1f, 0.62f, 0.3f) * 1.5f, "window");
            darkWindow = GameAssets.Emissive(new Color(0.3f, 0.35f, 0.6f), new Color(0.05f, 0.07f, 0.18f), "window");

            TierMats = new[]
            {
                GameAssets.Lit(new Color(0.44f, 0.43f, 0.42f), "soot", 1, 1, 0.04f),
                GameAssets.Lit(new Color(0.27f, 0.26f, 0.26f), "soot", 1, 1, 0.08f),
                GameAssets.Lit(new Color(0.31f, 0.2f, 0.12f), "soot", 1, 1, 0.3f),
                GameAssets.Lit(new Color(0.1f, 0.07f, 0.05f), "soot", 1, 1, 0.85f),
            };

            BuildStreet(rnd);
            for (int i = 0; i < RoofGeo.Houses; i++) BuildHouse(i, rnd);
            BuildRoof(RoofGeo.FrontPoint, RoofGeo.DownFront, RoofGeo.NormalFront, true);
            BuildRoof(RoofGeo.BackPoint, RoofGeo.DownBack, RoofGeo.NormalBack, false);
            var ridge = Make.Prim(PrimitiveType.Cube, "RidgeTiles", transform,
                new Vector3(RoofGeo.Length * 0.5f, RoofGeo.RidgeY + 0.02f, 0f), new Vector3(RoofGeo.Length + 0.3f, 0.26f, 0.26f), ridgeMat, true);
            ridge.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            BuildGableEnd(0f, -1f);
            BuildGableEnd(RoofGeo.Length, 1f);
            for (int i = 0; i < RoofGeo.Houses; i++) BuildChimney(i);
            BuildScaffold();
            Carts.Add(BuildCart(1.5f, true));
            Carts.Add(BuildCart(30f, false));
        }

        // ------------------------------------------------------------------ street and houses
        void BuildStreet(System.Random rnd)
        {
            var ground = Make.BoxMinMax("Street", transform, new Vector3(-40, -0.2f, -40), new Vector3(90, 0f, 30),
                Make.Tiled(cobble, 130, 70, 1.6f), true);
            ground.name = "Street";
            Make.BoxMinMax("Pavement", transform, new Vector3(-20, 0f, -6.3f), new Vector3(70, 0.14f, -4f), Make.Tiled(stone, 90, 2.3f, 1.2f), true);
            Make.BoxMinMax("FarPavement", transform, new Vector3(-20, 0f, -16.2f), new Vector3(70, 0.14f, -14f), Make.Tiled(stone, 90, 2.2f, 1.2f), true);

            // the terrace across the street, lit windows and all
            var neighbour = GameAssets.Lit(new Color(0.6f, 0.58f, 0.66f), "brick_neighbour", 1, 1, 0.05f);
            var darkRoof = GameAssets.Lit(new Color(0.3f, 0.32f, 0.4f), "roof_tiles", 1, 1, 0.2f);
            for (int i = 0; i < 9; i++)
            {
                float x0 = -12f + i * 7f;
                float h = 7.5f + (float)rnd.NextDouble() * 1.5f;
                Make.BoxMinMax("OppositeHouse", transform, new Vector3(x0, 0, -24f), new Vector3(x0 + 7f, h, -16.3f),
                    Make.Tiled(neighbour, 7, h, 1.4f));
                var r = Make.Prim(PrimitiveType.Cube, "OppositeRoof", transform, new Vector3(x0 + 3.5f, h + 1.2f, -20f),
                    new Vector3(7f, 3.2f, 3.2f), darkRoof);
                r.transform.localRotation = Quaternion.Euler(45f, 0, 0);
                for (int w = 0; w < 3; w++)
                for (int f = 0; f < 2; f++)
                {
                    bool lit = rnd.NextDouble() < 0.45;
                    var q = Make.Prim(PrimitiveType.Quad, "Window", transform, new Vector3(x0 + 1.4f + w * 2.1f, 2.2f + f * 3.2f, -16.28f),
                        new Vector3(1f, 1.4f, 1f), lit ? warmWindow : darkWindow);
                    q.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                }
                // stacks on the far roofs, some smoking
                Make.BoxMinMax("FarStack", transform, new Vector3(x0 + 3f, h + 1.5f, -20.5f), new Vector3(x0 + 4f, h + 3.4f, -19.5f), brick);
            }

            // street lamps
            for (int i = 0; i < 6; i++)
            {
                float x = -2f + i * 10f;
                Make.Prim(PrimitiveType.Cylinder, "LampPost", transform, new Vector3(x, 2f, -6.5f), new Vector3(0.12f, 2f, 0.12f), iron);
                Make.BoxMinMax("LampHead", transform, new Vector3(x - 0.22f, 3.95f, -6.72f), new Vector3(x + 0.22f, 4.4f, -6.28f), glowLamp);
                Make.PointLight("StreetLamp", transform, new Vector3(x, 3.8f, -6.5f), new Color(1f, 0.76f, 0.48f), 1.5f, 11f);
            }
        }

        void BuildHouse(int i, System.Random rnd)
        {
            var house = new GameObject("House_" + (i * 2 + 1)).transform;
            house.SetParent(transform, false);
            float x0 = i * RoofGeo.HouseW, x1 = x0 + RoofGeo.HouseW;
            var tint = Color.Lerp(new Color(0.9f, 0.82f, 0.78f), new Color(1f, 0.95f, 0.9f), (float)rnd.NextDouble());
            var b = new Material(brick) { color = tint };
            // only the four walls: the inside stays open so nothing blocks the flue shafts
            Make.BoxMinMax("Front", house, new Vector3(x0, 0, -4.15f), new Vector3(x1, RoofGeo.EavesY, -3.85f), Make.Tiled(b, 7, 7, 1.2f), true);
            Make.BoxMinMax("Back", house, new Vector3(x0, 0, 3.85f), new Vector3(x1, RoofGeo.EavesY, 4.15f), Make.Tiled(b, 7, 7, 1.2f), true);

            var doorColours = new[] { new Color(0.2f, 0.3f, 0.22f), new Color(0.45f, 0.1f, 0.1f), new Color(0.12f, 0.18f, 0.35f), new Color(0.15f, 0.12f, 0.1f) };
            var door = GameAssets.Lit(doorColours[i % doorColours.Length], "wood", 1, 1, 0.3f);
            Make.BoxMinMax("Door", house, new Vector3(x0 + 1.0f, 0.14f, -4.22f), new Vector3(x0 + 2.1f, 2.4f, -4.1f), door);
            Make.BoxMinMax("Step", house, new Vector3(x0 + 0.9f, 0.14f, -4.6f), new Vector3(x0 + 2.2f, 0.3f, -4.1f), stone);
            Make.Prim(PrimitiveType.Sphere, "Knob", house, new Vector3(x0 + 1.9f, 1.25f, -4.25f), Vector3.one * 0.08f,
                GameAssets.Lit(new Color(0.85f, 0.65f, 0.3f), null, 1, 1, 0.8f, 0.9f));
            WindowAt(house, new Vector3(x0 + 4.6f, 1.6f, -4.17f), new Vector2(1.6f, 1.6f), rnd.NextDouble() < 0.7);
            WindowAt(house, new Vector3(x0 + 1.6f, 4.8f, -4.17f), new Vector2(1.2f, 1.5f), rnd.NextDouble() < 0.5);
            WindowAt(house, new Vector3(x0 + 4.6f, 4.8f, -4.17f), new Vector2(1.2f, 1.5f), rnd.NextDouble() < 0.5);
            // party-wall bands so the terrace reads as six houses
            Make.BoxMinMax("Pier", house, new Vector3(x0 - 0.08f, 0, -4.25f), new Vector3(x0 + 0.08f, RoofGeo.EavesY, -4.1f),
                GameAssets.Lit(new Color(0.75f, 0.72f, 0.68f), "brick", 1, 1, 0.05f));
            // gutter line under the eaves
            Make.BoxMinMax("Fascia", house, new Vector3(x0, 6.62f, -4.42f), new Vector3(x1, 6.8f, -4.26f), iron);
        }

        void WindowAt(Transform parent, Vector3 centre, Vector2 size, bool lit)
        {
            Make.BoxMinMax("Sill", parent, centre + new Vector3(-size.x * 0.55f, -size.y * 0.5f - 0.08f, -0.1f),
                centre + new Vector3(size.x * 0.55f, -size.y * 0.5f, 0.05f), stone);
            Make.Prim(PrimitiveType.Quad, "Window", parent, centre, new Vector3(size.x, size.y, 1f), lit ? warmWindow : darkWindow);
        }

        /// <summary>One slope of the whole terrace, with a hole where each chimney stack passes through.</summary>
        void BuildRoof(System.Func<float, float, Vector3> point, Vector3 down, Vector3 normal, bool front)
        {
            var parent = new GameObject(front ? "FrontRoof" : "BackRoof").transform;
            parent.SetParent(transform, false);
            float holeS = RoofGeo.StackHalf / 0.8f;    // where the stack's footprint ends on the slope
            float end = RoofGeo.SlopeLen + RoofGeo.Overhang;
            for (int i = 0; i < RoofGeo.Houses; i++)
            {
                float x0 = i * RoofGeo.HouseW - (i == 0 ? 0.15f : 0f);
                float x1 = (i + 1) * RoofGeo.HouseW + (i == RoofGeo.Houses - 1 ? 0.15f : 0f);
                float cx = RoofGeo.HouseCentre(i);
                Slab(parent, point, down, normal, x0, cx - RoofGeo.StackHalf, 0f, end);
                Slab(parent, point, down, normal, cx + RoofGeo.StackHalf, x1, 0f, end);
                Slab(parent, point, down, normal, cx - RoofGeo.StackHalf, cx + RoofGeo.StackHalf, holeS, end);
            }
        }

        void Slab(Transform parent, System.Func<float, float, Vector3> point, Vector3 down, Vector3 normal,
            float xa, float xb, float s0, float s1)
        {
            const float thick = 0.14f;
            var centre = point((xa + xb) * 0.5f, (s0 + s1) * 0.5f) - normal * (thick * 0.5f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RoofSlab";
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            go.transform.rotation = Quaternion.LookRotation(down, normal);
            go.transform.localScale = new Vector3(xb - xa, thick, s1 - s0);
            go.GetComponent<Renderer>().sharedMaterial = Make.Tiled(roofMat, (xb - xa) / 1.2f, (s1 - s0) / 1.2f);
            go.AddComponent<RoofSurface>().Front = normal.z < 0f;
        }

        void BuildGableEnd(float x, float side)
        {
            var mesh = new Mesh { name = "Gable" };
            var a = new Vector3(x, RoofGeo.EavesY, -RoofGeo.HalfDepth);
            var c = new Vector3(x, RoofGeo.RidgeY, 0f);
            var b = new Vector3(x, RoofGeo.EavesY, RoofGeo.HalfDepth);
            mesh.vertices = new[] { a, c, b, a, b, c };
            mesh.uv = new[] { new Vector2(a.z, a.y), new Vector2(c.z, c.y), new Vector2(b.z, b.y), new Vector2(a.z, a.y), new Vector2(b.z, b.y), new Vector2(c.z, c.y) };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
            mesh.RecalculateNormals();
            var go = new GameObject("GableTop");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Make.Tiled(brick, 1f, 1f, 1.2f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Make.BoxMinMax("GableWall", transform, new Vector3(x - (side > 0 ? 0f : 0.3f), 0, -4.15f),
                new Vector3(x + (side > 0 ? 0.3f : 0f), RoofGeo.EavesY, 4.15f), Make.Tiled(brick, 8, 7, 1.2f), true);
        }

        // ------------------------------------------------------------------ chimneys
        void BuildChimney(int i)
        {
            float cx = RoofGeo.HouseCentre(i);
            float top = RoofGeo.StackTop, sb = RoofGeo.StackBase, o = RoofGeo.StackHalf, f = RoofGeo.FlueHalf;
            var root = new GameObject("Chimney_" + (i * 2 + 1)).transform;
            root.SetParent(transform, false);
            var ch = root.gameObject.AddComponent<Chimney>();
            ch.Configure(i, Addresses[i], new Vector3(cx, top, 0f), Depths[i], Contracts[i], ValueMults[i], Hardness[i],
                1234 + i * 977, Finds[i]);

            var tint = new Material(brick) { color = Color.Lerp(new Color(0.8f, 0.6f, 0.52f), new Color(0.95f, 0.8f, 0.72f), i / 5f) };
            var stackMat = Make.Tiled(tint, 1.5f, 1.75f, 0.9f);
            Part(ch, Make.BoxMinMax("StackFront", root, new Vector3(cx - o, sb, -o), new Vector3(cx + o, top, -f), stackMat, true));
            Part(ch, Make.BoxMinMax("StackBack", root, new Vector3(cx - o, sb, f), new Vector3(cx + o, top, o), stackMat, true));
            Part(ch, Make.BoxMinMax("StackLeft", root, new Vector3(cx - o, sb, -f), new Vector3(cx - f, top, f), stackMat, true));
            Part(ch, Make.BoxMinMax("StackRight", root, new Vector3(cx + f, sb, -f), new Vector3(cx + o, top, f), stackMat, true));
            // corbelled crown
            float k = o + 0.07f;
            Make.BoxMinMax("CrownF", root, new Vector3(cx - k, top - 0.2f, -k), new Vector3(cx + k, top - 0.06f, -f), stackMat);
            Make.BoxMinMax("CrownB", root, new Vector3(cx - k, top - 0.2f, f), new Vector3(cx + k, top - 0.06f, k), stackMat);
            Make.BoxMinMax("CrownL", root, new Vector3(cx - k, top - 0.2f, -f), new Vector3(cx - f, top - 0.06f, f), stackMat);
            Make.BoxMinMax("CrownR", root, new Vector3(cx + f, top - 0.2f, -f), new Vector3(cx + k, top - 0.06f, f), stackMat);

            // the flue shaft runs down through the house to a hearth slab
            float bottom = ch.Bottom;
            float depth = sb - bottom;
            var flueMat = Make.Tiled(flueBrick, 0.9f, depth, 0.6f);
            const float t = 0.15f;
            Make.BoxMinMax("FlueFront", root, new Vector3(cx - f - t, bottom - 0.2f, -f - t), new Vector3(cx + f + t, sb, -f), flueMat, true);
            Make.BoxMinMax("FlueBack", root, new Vector3(cx - f - t, bottom - 0.2f, f), new Vector3(cx + f + t, sb, f + t), flueMat, true);
            Make.BoxMinMax("FlueLeft", root, new Vector3(cx - f - t, bottom - 0.2f, -f), new Vector3(cx - f, sb, f), flueMat, true);
            Make.BoxMinMax("FlueRight", root, new Vector3(cx + f, bottom - 0.2f, -f), new Vector3(cx + f + t, sb, f), flueMat, true);
            Make.BoxMinMax("Hearth", root, new Vector3(cx - f, bottom - 0.2f, -f), new Vector3(cx + f, bottom, f), flueMat, true);

            // invisible grate: you can't fall in, but the brush (raycasts) goes straight through
            var grate = new GameObject("Grate");
            grate.transform.SetParent(root, false);
            grate.transform.position = new Vector3(cx, top + 0.02f, 0f);
            grate.layer = 2; // Ignore Raycast
            grate.AddComponent<BoxCollider>().size = new Vector3(f * 2f, 0.06f, f * 2f);

            if (Contracts[i] > 0)
            {
                ch.Cover = Make.BoxMinMax("CoverBoard", root, new Vector3(cx - 0.62f, top, -0.62f), new Vector3(cx + 0.62f, top + 0.06f, 0.62f), wood, true);
                Part(ch, ch.Cover);
                var tag = Make.BoxMinMax("Tag", root, new Vector3(cx - 0.18f, top + 0.06f, -0.3f), new Vector3(cx + 0.18f, top + 0.075f, 0.05f),
                    GameAssets.Lit(new Color(0.7f, 0.15f, 0.1f)));
                tag.transform.SetParent(ch.Cover.transform, true);
            }

            var smokeMat = GameAssets.Transparent("particle_soft", new Color(0.55f, 0.55f, 0.6f, 0.45f));
            var smoke = Make.Particles("Smoke", root, new Vector3(cx, top + 0.1f, 0f), smokeMat);
            var m = smoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startColor = new Color(0.55f, 0.55f, 0.6f, 0.4f);
            var sh = smoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.3f;
            smoke.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sol = smoke.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 3f));
            RoofFX.Fade(smoke);
            var em = smoke.emission; em.rateOverTime = 2.5f;
            ch.Smoke = smoke; // stays inactive until the chimney is swept

            Chimneys.Add(ch);
        }

        static void Part(Chimney ch, GameObject go) => go.AddComponent<ChimneyPart>().Chimney = ch;

        // ------------------------------------------------------------------ scaffold and carts
        void BuildScaffold()
        {
            var root = new GameObject("Scaffold").transform;
            root.SetParent(transform, false);
            const float y = 8.5f, x0 = -5f, x1 = -0.02f, z0 = -4.6f, z1 = -0.6f;
            Make.BoxMinMax("Boards", root, new Vector3(x0, y - 0.12f, z0), new Vector3(x1, y, z1), Make.Tiled(wood, 5, 4, 1f), true);
            foreach (var p in new[] { new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(-0.2f, z0), new Vector2(-0.2f, z1) })
                Make.Prim(PrimitiveType.Cylinder, "Pole", root, new Vector3(p.x, y * 0.5f, p.y), new Vector3(0.09f, y * 0.5f + 0.6f, 0.09f), iron);
            // guard rails on the open sides
            Make.BoxMinMax("RailW", root, new Vector3(x0 - 0.05f, y, z0), new Vector3(x0 + 0.05f, y + 1.05f, z1), iron, true);
            Make.BoxMinMax("RailS", root, new Vector3(x0, y, z0 - 0.05f), new Vector3(x1, y + 1.05f, z0 + 0.05f), iron, true);
            Make.BoxMinMax("RailN", root, new Vector3(x0, y, z1 - 0.05f), new Vector3(x1 - 0.8f, y + 1.05f, z1 + 0.05f), iron, true);

            // the sell hopper: a funnel box with a chute down to a barrow
            var hopper = Make.BoxMinMax("SellHopper", root, new Vector3(-4.6f, y, -1.6f), new Vector3(-3.6f, y + 0.9f, -0.75f), wood, true);
            hopper.AddComponent<SellHopper>();
            Make.BoxMinMax("HopperMouth", hopper.transform, new Vector3(-0.42f, 0.5f, -0.42f), new Vector3(0.42f, 0.52f, 0.42f),
                GameAssets.Lit(new Color(0.06f, 0.05f, 0.05f), "soot", 1, 1, 0.05f));
            Make.BoxMinMax("HopperBand", hopper.transform, new Vector3(-0.52f, 0.35f, -0.52f), new Vector3(0.52f, 0.42f, 0.52f), iron);
            Hopper = hopper.transform;
            Make.PointLight("ScaffoldLantern", root, new Vector3(-4.2f, y + 1.6f, -2.6f), new Color(1f, 0.8f, 0.55f), 1.4f, 7f);
            Make.Prim(PrimitiveType.Cube, "Lantern", root, new Vector3(-4.2f, y + 1.45f, -2.6f), new Vector3(0.18f, 0.25f, 0.18f), glowLamp);
            Make.Prim(PrimitiveType.Cylinder, "LanternPole", root, new Vector3(-4.2f, y + 0.65f, -2.6f), new Vector3(0.05f, 0.65f, 0.05f), iron);
        }

        MerchantCart BuildCart(float xc, bool active)
        {
            var root = new GameObject("MerchantCart").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(xc, 0.14f, -4.95f);
            var cart = root.gameObject.AddComponent<MerchantCart>();
            cart.CentreX = xc;
            cart.ColMin = Mathf.CeilToInt((xc - 1.0f) / SootLine.Cell);
            cart.ColMax = Mathf.FloorToInt((xc + 1.0f) / SootLine.Cell);
            var cartWood = GameAssets.Lit(new Color(0.55f, 0.38f, 0.25f), "wood", 1, 1, 0.2f);
            Make.BoxMinMax("Bed", root, new Vector3(-1.05f, 0.55f, -0.55f), new Vector3(1.05f, 0.65f, 0.55f), cartWood);
            Make.BoxMinMax("SideF", root, new Vector3(-1.05f, 0.65f, -0.6f), new Vector3(1.05f, 1.1f, -0.52f), cartWood);
            Make.BoxMinMax("SideB", root, new Vector3(-1.05f, 0.65f, 0.52f), new Vector3(1.05f, 1.1f, 0.6f), cartWood);
            Make.BoxMinMax("SideL", root, new Vector3(-1.1f, 0.65f, -0.6f), new Vector3(-1.02f, 1.1f, 0.6f), cartWood);
            Make.BoxMinMax("SideR", root, new Vector3(1.02f, 0.65f, -0.6f), new Vector3(1.1f, 1.1f, 0.6f), cartWood);
            foreach (float z in new[] { -0.68f, 0.68f })
            {
                var w = Make.Prim(PrimitiveType.Cylinder, "Wheel", root, new Vector3(0.1f, 0.48f, z), new Vector3(0.95f, 0.05f, 0.95f), iron);
                w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Make.BoxMinMax("Shaft", root, new Vector3(-2.2f, 0.55f, -0.08f), new Vector3(-1.05f, 0.62f, 0.08f), cartWood);
            var pile = Make.Prim(PrimitiveType.Sphere, "SootPile", root, new Vector3(0f, 1.05f, 0f), Vector3.one,
                GameAssets.Lit(new Color(0.1f, 0.09f, 0.08f), "soot", 1, 1, 0.05f));
            // the merchant himself, waiting with his lantern
            var coat = GameAssets.Lit(new Color(0.22f, 0.2f, 0.26f), "burlap", 1, 1, 0.05f);
            Make.Prim(PrimitiveType.Capsule, "Merchant", root, new Vector3(1.6f, 0.85f, -0.9f), new Vector3(0.55f, 0.85f, 0.45f), coat);
            Make.Prim(PrimitiveType.Sphere, "Head", root, new Vector3(1.6f, 1.85f, -0.9f), Vector3.one * 0.32f,
                GameAssets.Lit(new Color(0.85f, 0.65f, 0.55f)));
            Make.Prim(PrimitiveType.Cylinder, "Hat", root, new Vector3(1.6f, 2.12f, -0.9f), new Vector3(0.3f, 0.14f, 0.3f), iron);
            Make.Prim(PrimitiveType.Cube, "Lantern", root, new Vector3(1.95f, 1.15f, -1.05f), new Vector3(0.14f, 0.2f, 0.14f), glowLamp);
            Make.PointLight("CartLantern", root, new Vector3(1.95f, 1.3f, -1.1f), new Color(1f, 0.78f, 0.5f), 1.2f, 6f);
            cart.Init(pile.transform);
            root.gameObject.SetActive(active);
            return cart;
        }

        public MerchantCart CartUnder(int col)
        {
            foreach (var c in Carts)
                if (c.Active && col >= c.ColMin && col <= c.ColMax) return c;
            return null;
        }
    }

    /// <summary>Tags a roof slab collider so the build tool can find the slope under the crosshair.</summary>
    public class RoofSurface : MonoBehaviour { public bool Front; }
}
