using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>Marks a collider (stack wall, cover board, grate, machine) as belonging to a chimney.</summary>
    public class ChimneyPart : MonoBehaviour
    {
        public Chimney Chimney;
        public bool IsMachine;
    }

    public class RoofSootBlock
    {
        public int X, Y, Z;
        public int Tier;
        public float Hp, MaxHp, Value;
        public GameObject Go;
        public Vector3 BaseScale;
    }

    /// <summary>
    /// One chimney stack on the ridge with a vertical flue packed with soot: a W x D x W grid of cubes
    /// (y = 0 is the bottom). You dig it from the top, so deeper soot needs longer rods.
    /// Also holds the finds buried in it, the optional rotary machine and the smoke you earn by sweeping it.
    /// </summary>
    public class Chimney : MonoBehaviour
    {
        public static readonly float[] TierHp = { 0.35f, 0.7f, 1.6f, 3.4f };
        public static readonly float[] TierValue = { 1f, 1f, 2f, 4f };
        public static readonly string[] TierName = { "loose soot", "soot", "caked soot", "tar crust" };

        public int Index;
        public string Address;
        public int W = 6, D = 32;
        public float Cell = 0.15f;
        public Vector3 Centre;          // x/z of the flue, y = top of the stack
        public float SootTop => Centre.y - 0.08f;
        public float Bottom => SootTop - D * Cell;
        public Vector3 Min => new Vector3(Centre.x - W * Cell * 0.5f, Bottom, Centre.z - W * Cell * 0.5f);
        public int ContractCost;
        public float ValueMult = 1f;
        public float Hardness;          // shifts the tier mix toward tar
        public bool Unlocked { get; private set; }
        public bool Built { get; private set; }
        public bool Swept;
        public int Total { get; private set; }
        public int Remaining { get; private set; }
        public float CleanFraction => Total == 0 ? 0f : 1f - Remaining / (float)Total;
        public readonly List<FindItem> Finds = new List<FindItem>();
        public RotaryMachine Machine;
        public GameObject Cover;
        public ParticleSystem Smoke;

        /// <summary>(block, world position, chimney, source) - source is the machine or null for the player.</summary>
        public event Action<RoofSootBlock, Vector3, Chimney, RotaryMachine> BlockBroken;

        RoofSootBlock[,,] grid;
        readonly Dictionary<Collider, RoofSootBlock> byCollider = new Dictionary<Collider, RoofSootBlock>();
        [NoAutoStaticsCleanup] static readonly Collider[] overlap = new Collider[512];
        Material[] tierMats;
        int seed;
        (string name, int value, FindShape shape)[] findSpecs;

        public void Configure(int index, string address, Vector3 centre, int depth, int contract, float valueMult,
            float hardness, int seed, (string, int, FindShape)[] finds)
        {
            Index = index; Address = address; Centre = centre; D = depth; ContractCost = contract;
            ValueMult = valueMult; Hardness = hardness; this.seed = seed; findSpecs = finds;
        }

        public void Unlock(Material[] tiers)
        {
            if (Unlocked) return;
            Unlocked = true;
            tierMats = tiers;
            if (Cover != null) Destroy(Cover);
            BuildSoot();
        }

        void BuildSoot()
        {
            if (Built) return;
            Built = true;
            grid = new RoofSootBlock[W, D, W];
            var rnd = new System.Random(seed);
            float off = (float)rnd.NextDouble() * 100f;

            // pick find cells first so no cube is created there
            var findCells = new List<Vector3Int>();
            foreach (var f in findSpecs)
            {
                Vector3Int c;
                int guard = 0;
                do
                {
                    c = new Vector3Int(rnd.Next(1, W - 1), rnd.Next(Mathf.RoundToInt(D * 0.08f), Mathf.RoundToInt(D * 0.8f)), rnd.Next(1, W - 1));
                } while (findCells.Contains(c) && ++guard < 50);
                findCells.Add(c);
            }

            for (int y = 0; y < D; y++)
            for (int x = 0; x < W; x++)
            for (int z = 0; z < W; z++)
            {
                var cell = new Vector3Int(x, y, z);
                if (findCells.Contains(cell)) continue;
                float depth01 = 1f - y / (float)(D - 1);   // 0 at the top, 1 at the bottom
                bool edge = x == 0 || z == 0 || x == W - 1 || z == W - 1;
                float noise = Mathf.PerlinNoise(x * 0.4f + off, y * 0.25f + z * 0.4f);
                float score = depth01 * 0.7f + (edge ? 0.15f : 0f) + (noise - 0.5f) * 0.5f + Hardness;
                int tier = score < 0.25f ? 0 : score < 0.5f ? 1 : score < 0.75f ? 2 : 3;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Soot";
                go.transform.SetParent(transform, false);
                go.transform.position = CellCentre(x, y, z) + new Vector3(
                    ((float)rnd.NextDouble() - 0.5f) * Cell * 0.12f, 0f, ((float)rnd.NextDouble() - 0.5f) * Cell * 0.12f);
                float j = 1.0f + (float)rnd.NextDouble() * 0.12f;
                var scale = new Vector3(j, j * (0.9f + (float)rnd.NextDouble() * 0.2f), j) * Cell;
                go.transform.localScale = scale;
                go.transform.rotation = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 16f,
                    (float)rnd.NextDouble() * 90f, ((float)rnd.NextDouble() - 0.5f) * 16f);
                go.GetComponent<Renderer>().sharedMaterial = tierMats[tier];
                var b = new RoofSootBlock
                {
                    X = x, Y = y, Z = z, Tier = tier, Go = go, BaseScale = scale,
                    MaxHp = TierHp[tier], Hp = TierHp[tier], Value = TierValue[tier] * ValueMult
                };
                grid[x, y, z] = b;
                byCollider[go.GetComponent<Collider>()] = b;
                Total++;
            }
            Remaining = Total;

            for (int i = 0; i < findSpecs.Length; i++)
            {
                var spec = findSpecs[i];
                var item = new GameObject("Find_" + spec.name).AddComponent<FindItem>();
                item.transform.SetParent(transform, false);
                item.Init(spec.name, spec.value, spec.shape, this, findCells[i], CellCentre(findCells[i].x, findCells[i].y, findCells[i].z));
                Finds.Add(item);
            }
        }

        public Vector3 CellCentre(int x, int y, int z) => Min + new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, (z + 0.5f) * Cell);

        public bool TryGetBlock(Collider c, out RoofSootBlock b)
        {
            b = null;
            return c != null && Built && byCollider.TryGetValue(c, out b);
        }

        /// <summary>True when nothing sits directly on top of a cell (it can be seen from the opening).</summary>
        public bool IsExposed(Vector3Int cell)
        {
            for (int y = cell.y + 1; y < D; y++)
                if (grid[cell.x, y, cell.z] != null) return false;
            return true;
        }

        public int Scrub(Vector3 centre, float radius, float power, float dt, RotaryMachine source)
        {
            if (!Built) return 0;
            int n = Physics.OverlapSphereNonAlloc(centre, radius, overlap, ~0, QueryTriggerInteraction.Ignore);
            int touched = 0;
            for (int i = 0; i < n; i++)
            {
                if (!byCollider.TryGetValue(overlap[i], out var b)) continue;
                touched++;
                float dist = Vector3.Distance(centre, b.Go.transform.position);
                b.Hp -= power * dt * (1f - Mathf.Clamp01(dist / radius) * 0.6f);
                if (b.Hp <= 0f) Break(b, source);
                else b.Go.transform.localScale = b.BaseScale * Mathf.Lerp(0.55f, 1f, b.Hp / b.MaxHp);
            }
            return touched;
        }

        void Break(RoofSootBlock b, RotaryMachine source)
        {
            var pos = b.Go.transform.position;
            byCollider.Remove(b.Go.GetComponent<Collider>());
            grid[b.X, b.Y, b.Z] = null;
            Destroy(b.Go);
            Remaining--;
            BlockBroken?.Invoke(b, pos, this, source);
        }

        /// <summary>Height of the highest cube still in the flue (the bottom when empty).</summary>
        public float TopRemainingY()
        {
            if (!Built || Remaining <= 0) return Bottom;
            for (int y = D - 1; y >= 0; y--)
                for (int x = 0; x < W; x++)
                    for (int z = 0; z < W; z++)
                        if (grid[x, y, z] != null) return Min.y + (y + 0.5f) * Cell;
            return Bottom;
        }

        /// <summary>Distance from a point to the nearest find still buried here (infinity if none).</summary>
        public float NearestFindDistance(Vector3 p)
        {
            float best = float.PositiveInfinity;
            foreach (var f in Finds)
                if (!f.Collected) best = Mathf.Min(best, Vector3.Distance(p, f.transform.position));
            return best;
        }

        public int FindsLeft { get { int n = 0; foreach (var f in Finds) if (!f.Collected) n++; return n; } }

        // ------------------------------------------------------------------ debug helpers
        public void BreakUntil(float fraction)
        {
            if (!Built) return;
            int target = Mathf.CeilToInt(Total * Mathf.Clamp01(fraction));
            // break from the top down, like real digging
            for (int y = D - 1; y >= 0 && Total - Remaining < target; y--)
                for (int x = 0; x < W && Total - Remaining < target; x++)
                    for (int z = 0; z < W && Total - Remaining < target; z++)
                        if (grid[x, y, z] != null) Break(grid[x, y, z], null);
        }

        public void ExposeFinds()
        {
            if (!Built) return;
            foreach (var f in Finds)
                for (int y = f.Cell.y + 1; y < D; y++)
                    if (grid[f.Cell.x, y, f.Cell.z] != null) Break(grid[f.Cell.x, y, f.Cell.z], null);
        }
    }
}
