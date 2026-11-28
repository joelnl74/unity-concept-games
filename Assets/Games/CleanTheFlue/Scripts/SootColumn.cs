using System;
using System.Collections.Generic;
using UnityEngine;

namespace CleanTheFlue
{
    public enum SootTier { Loose = 0, Soot = 1, Caked = 2, Tar = 3 }

    public class SootBlock
    {
        public int X, Y, Z;
        public SootTier Tier;
        public float Hp, MaxHp;
        public float Value;
        public GameObject Go;
        public Vector3 BaseScale;
    }

    /// <summary>
    /// The flue packed with soot: a W x H x D grid of small cubes. Each cube has hit points by tier
    /// (loose soot breaks fast, tar crust slowly) and is worth soot units when it breaks.
    /// Grid z = 0 is the face nearest the camera.
    /// </summary>
    public class SootColumn : MonoBehaviour
    {
        public static readonly float[] TierHp = { 0.3f, 0.6f, 1.4f, 3.2f };
        public static readonly float[] TierValue = { 1f, 1f, 2f, 4f };
        public static readonly string[] TierName = { "loose soot", "soot", "caked soot", "tar crust" };

        public int W { get; private set; }
        public int H { get; private set; }
        public int D { get; private set; }
        public float Cell { get; private set; }
        public Vector3 Min { get; private set; }
        public int Total { get; private set; }
        public int Remaining { get; private set; }
        public float CleanFraction => Total == 0 ? 1f : 1f - Remaining / (float)Total;
        public Vector3Int HiddenSlot { get; private set; }

        /// <summary>Raised when a cube breaks: (block, world position).</summary>
        public event Action<SootBlock, Vector3> BlockBroken;

        SootBlock[,,] grid;
        readonly Dictionary<Collider, SootBlock> byCollider = new Dictionary<Collider, SootBlock>();
        readonly Collider[] overlap = new Collider[512];

        public void Build(Vector3 min, int w, int h, int d, float cell, Material[] tierMaterials, int seed)
        {
            Min = min; W = w; H = h; D = d; Cell = cell;
            grid = new SootBlock[w, h, d];
            var rnd = new System.Random(seed);
            float noiseOffset = (float)rnd.NextDouble() * 100f;

            // the lost ring hides one layer behind the front, in the lower half of the flue
            HiddenSlot = new Vector3Int(rnd.Next(2, w - 2), rnd.Next(Mathf.RoundToInt(h * 0.12f), Mathf.RoundToInt(h * 0.45f)), 2);

            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            for (int z = 0; z < d; z++)
            {
                if (x == HiddenSlot.x && y == HiddenSlot.y && z == HiddenSlot.z) continue;

                // deeper (lower) and nearer the walls = harder, plus noise for clumps
                float depth01 = 1f - y / (float)(h - 1);
                float edge = (x == 0 || x == w - 1 || z == d - 1) ? 1f : 0f;
                float noise = Mathf.PerlinNoise(x * 0.35f + noiseOffset, y * 0.22f + z * 0.5f);
                float score = depth01 * 0.7f + edge * 0.22f + (noise - 0.5f) * 0.55f;
                SootTier tier = score < 0.25f ? SootTier.Loose : score < 0.5f ? SootTier.Soot
                    : score < 0.74f ? SootTier.Caked : SootTier.Tar;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Soot";
                go.transform.SetParent(transform, false);
                // slightly oversized, jittered lumps so the mass reads as packed soot, not a tiled wall
                go.transform.localPosition = CellCentre(x, y, z) + new Vector3(
                    ((float)rnd.NextDouble() - 0.5f) * cell * 0.18f, ((float)rnd.NextDouble() - 0.5f) * cell * 0.18f, 0f);
                float jitter = 1.0f + (float)rnd.NextDouble() * 0.16f;
                var scale = new Vector3(jitter, jitter * (0.85f + (float)rnd.NextDouble() * 0.25f), jitter) * cell;
                go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(
                    ((float)rnd.NextDouble() - 0.5f) * 24f, ((float)rnd.NextDouble() - 0.5f) * 24f,
                    ((float)rnd.NextDouble() - 0.5f) * 30f);
                go.GetComponent<Renderer>().sharedMaterial = tierMaterials[(int)tier];

                var block = new SootBlock
                {
                    X = x, Y = y, Z = z, Tier = tier, Go = go, BaseScale = scale,
                    MaxHp = TierHp[(int)tier], Hp = TierHp[(int)tier], Value = TierValue[(int)tier]
                };
                grid[x, y, z] = block;
                byCollider[go.GetComponent<Collider>()] = block;
                Total++;
            }
            Remaining = Total;
        }

        public Vector3 CellCentre(int x, int y, int z)
        {
            return Min + new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, (z + 0.5f) * Cell);
        }

        public bool IsSoot(Collider c) => c != null && byCollider.ContainsKey(c);

        public bool ContainsPoint(Vector3 p, float margin)
        {
            Vector3 max = Min + new Vector3(W, H, D) * Cell;
            return p.x > Min.x - margin && p.x < max.x + margin && p.y > Min.y - margin && p.y < max.y + margin;
        }

        /// <summary>The plane the brush slides on when the ray passes through a cleared hole.</summary>
        public float WorkPlaneZ => Min.z + Cell * D * 0.5f;

        /// <summary>True while any cube sits in front of the given slot (nearer the camera).</summary>
        public bool IsCoveredInFront(Vector3Int slot)
        {
            for (int z = 0; z < slot.z; z++)
                if (grid[slot.x, slot.y, z] != null) return true;
            return false;
        }

        /// <summary>Scrub a sphere: damages cubes inside, nearer the centre harder. Returns cubes touched.</summary>
        public int Scrub(Vector3 centre, float radius, float power, float dt)
        {
            int n = Physics.OverlapSphereNonAlloc(centre, radius, overlap, ~0, QueryTriggerInteraction.Ignore);
            int touched = 0;
            for (int i = 0; i < n; i++)
            {
                if (!byCollider.TryGetValue(overlap[i], out var b)) continue;
                touched++;
                float dist = Vector3.Distance(centre, b.Go.transform.position);
                float falloff = 1f - Mathf.Clamp01(dist / radius) * 0.6f;
                b.Hp -= power * dt * falloff;
                if (b.Hp <= 0f) Break(b);
                else b.Go.transform.localScale = b.BaseScale * Mathf.Lerp(0.55f, 1f, b.Hp / b.MaxHp);
            }
            return touched;
        }

        void Break(SootBlock b)
        {
            Vector3 pos = b.Go.transform.position;
            byCollider.Remove(b.Go.GetComponent<Collider>());
            grid[b.X, b.Y, b.Z] = null;
            Destroy(b.Go);
            Remaining--;
            BlockBroken?.Invoke(b, pos);
        }

        /// <summary>World height of the highest row that still holds soot (the flue bottom when empty).</summary>
        public float TopSootHeight()
        {
            if (Remaining <= 0) return Min.y;
            for (int y = H - 1; y >= 0; y--)
                for (int x = 0; x < W; x++)
                    for (int z = 0; z < D; z++)
                        if (grid[x, y, z] != null) return Min.y + (y + 0.5f) * Cell;
            return Min.y;
        }

        // ------------------------------------------------------------------ debug helpers
        /// <summary>Breaks every cube in front of a slot (and its direct neighbours) so it becomes visible.</summary>
        public void ClearInFrontOf(Vector3Int slot)
        {
            for (int z = 0; z < slot.z; z++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int x = slot.x + dx, y = slot.y + dy;
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        var b = grid[x, y, z];
                        if (b != null) Break(b);
                    }
        }

        public void BreakRandom(int count)
        {
            var alive = new List<SootBlock>();
            foreach (var b in grid) if (b != null) alive.Add(b);
            var rnd = new System.Random();
            for (int i = 0; i < count && alive.Count > 0; i++)
            {
                int k = rnd.Next(alive.Count);
                Break(alive[k]);
                alive[k] = alive[alive.Count - 1];
                alive.RemoveAt(alive.Count - 1);
            }
        }

        public void BreakUntil(float cleanFraction)
        {
            int target = Mathf.CeilToInt(Total * Mathf.Clamp01(cleanFraction));
            int broken = Total - Remaining;
            if (target > broken) BreakRandom(target - broken);
        }

        /// <summary>
        /// Picks a spot for the rotary brush: a random cube from the topmost rows still holding soot.
        /// </summary>
        public bool TryFindWorkTarget(System.Random rnd, out Vector3 pos)
        {
            pos = Vector3.zero;
            if (Remaining <= 0) return false;
            int top = -1;
            for (int y = H - 1; y >= 0 && top < 0; y--)
                for (int x = 0; x < W && top < 0; x++)
                    for (int z = 0; z < D; z++)
                        if (grid[x, y, z] != null) { top = y; break; }
            if (top < 0) return false;

            var candidates = new List<SootBlock>();
            for (int y = top; y >= Mathf.Max(0, top - 3); y--)
                for (int x = 0; x < W; x++)
                    for (int z = 0; z < D; z++)
                        if (grid[x, y, z] != null) candidates.Add(grid[x, y, z]);
            if (candidates.Count == 0) return false;
            var pick = candidates[rnd.Next(candidates.Count)];
            pos = pick.Go.transform.position;
            return true;
        }
    }
}
