using System;
using System.Collections.Generic;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    public enum PieceKind { Chute, Downpipe }
    public enum Flow { Down, Right, Left }

    /// <summary>A placed piece of the soot line (on the root of its visual, with a collider for the build tool).</summary>
    public class SootPiece : MonoBehaviour
    {
        public int C, R;
        public PieceKind Kind;
        public Flow Dir;
        public Transform Pipe;   // downpipes: the vertical pipe, rebuilt when a cart appears under it
    }

    /// <summary>
    /// The automation layer. The front roof slope is a grid of 0.5 m cells (columns along the terrace, rows from the
    /// ridge down to the gutter). Rotary machines drop bags of soot from a spout onto the cell in front of their stack.
    /// You lay chutes (down-slope or sideways, never uphill) to carry the bags along, and a downpipe on the gutter row
    /// drops them into the soot merchant's cart in the street. No cart below the pipe? The bag bursts on the pavement.
    /// A chute that leads nowhere tips its bags off the roof.
    /// </summary>
    public class SootLine : MonoBehaviour
    {
        public const float Cell = 0.5f;
        public const int Rows = 10;
        public const int PortRow = 2;
        public const int ChuteCost = 12, PipeCost = 150;
        public const float BagSize = 20f;
        public static int Cols => Mathf.RoundToInt(RoofGeo.Length / Cell);

        class Bag
        {
            public float Units;
            public int C, R, ToC, ToR;
            public float T;
            public bool Moving, Jammed, Done;
            public Transform Go;
            public List<Vector3> Path;
            public int PathIndex;
            public float PathSpeed;
            public Action OnPathDone;
        }

        RoofWorld world;
        RoofUpgrades up;
        RoofEconomy eco;
        SootPiece[,] pieces;
        Bag[,] occ;
        readonly List<Bag> bags = new List<Bag>();
        Material wood, lead, iron, arrow, bagMat, ghostOk, ghostWarn, ghostBad, portMat, cartZoneMat;
        Transform overlay;

        public int Chutes { get; private set; }
        public int Pipes { get; private set; }
        public int BagsShipped { get; private set; }
        public int BagsLost { get; private set; }
        public int Earned { get; private set; }
        public int InTransit => bags.Count;
        public int Jammed { get { int n = 0; foreach (var b in bags) if (b.Jammed) n++; return n; } }

        /// <summary>(coins, where) when a bag lands in a cart.</summary>
        public event Action<int, Vector3> Sold;
        /// <summary>(where, why) when a bag is lost.</summary>
        public event Action<Vector3, string> Lost;
        public event Action Changed;

        public bool Unlocked => up.Level(RoofUpgrade.Chute) >= 1;
        public float Speed => up.Level(RoofUpgrade.Chute) >= 2 ? 3.4f : 1.7f;   // cells per second

        public void Init(RoofWorld w, RoofUpgrades u, RoofEconomy e)
        {
            world = w; up = u; eco = e;
            pieces = new SootPiece[Cols + 1, Rows];
            occ = new Bag[Cols + 1, Rows];
            wood = GameAssets.Lit(new Color(0.62f, 0.46f, 0.32f), "wood", 1, 1, 0.25f);
            lead = GameAssets.Lit(new Color(0.32f, 0.34f, 0.38f), null, 1, 1, 0.45f, 0.5f);
            iron = GameAssets.Lit(new Color(0.14f, 0.14f, 0.15f), null, 1, 1, 0.4f, 0.6f);
            arrow = GameAssets.Emissive(new Color(1f, 0.6f, 0.2f), new Color(0.6f, 0.3f, 0.05f));
            bagMat = GameAssets.Lit(new Color(0.75f, 0.62f, 0.45f), "burlap", 1, 1, 0.05f);
            ghostOk = Ghost(new Color(0.4f, 1f, 0.45f, 0.45f));
            ghostWarn = Ghost(new Color(1f, 0.75f, 0.2f, 0.45f));
            ghostBad = Ghost(new Color(1f, 0.25f, 0.2f, 0.45f));
            portMat = Ghost(new Color(0.35f, 0.8f, 1f, 0.55f));
            cartZoneMat = Ghost(new Color(0.45f, 1f, 0.45f, 0.4f));
        }

        static Material Ghost(Color c)
        {
            var m = new Material(GameAssets.FindShader("Sprites/Default", "Unlit/Color"));
            m.color = c;
            m.renderQueue = 3100;
            return m;
        }

        // ------------------------------------------------------------------ grid helpers
        public static Vector3 CellPos(int c, int r) => RoofGeo.FrontPoint(c * Cell, (r + 0.5f) * Cell) + RoofGeo.NormalFront * 0.02f;
        public static bool InGrid(int c, int r) => c >= 1 && c < Cols && r >= 0 && r < Rows;
        public static Vector3 FlowDir(Flow f) => f == Flow.Down ? RoofGeo.DownFront : f == Flow.Right ? Vector3.right : Vector3.left;
        static Vector2Int Step(Flow f) => f == Flow.Down ? new Vector2Int(0, 1) : f == Flow.Right ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);

        public static bool IsStack(int c, int r)
        {
            if (r > 1) return false;
            for (int i = 0; i < RoofGeo.Houses; i++)
                if (Mathf.Abs(c - RoofWorld.ChimneyCol(i)) <= 1) return true;
            return false;
        }

        public static Vector2Int PortOf(int chimney) => new Vector2Int(RoofWorld.ChimneyCol(chimney), PortRow);

        public static bool CellFromPoint(Vector3 p, out int c, out int r)
        {
            float s = RoofGeo.FrontS(p);
            c = Mathf.RoundToInt(p.x / Cell);
            r = Mathf.FloorToInt(s / Cell);
            return s >= 0f && InGrid(c, r);
        }

        public SootPiece At(int c, int r) => InGrid(c, r) ? pieces[c, r] : null;
        public static int CostOf(PieceKind k) => k == PieceKind.Chute ? ChuteCost : PipeCost;
        static string HouseAt(float x) => "No. " + (Mathf.Clamp(Mathf.FloorToInt(x / RoofGeo.HouseW), 0, RoofGeo.Houses - 1) * 2 + 1);

        /// <summary>Null if the piece can go here; otherwise why not. <paramref name="warning"/> is set for legal but silly spots.</summary>
        public string CanPlace(PieceKind kind, int c, int r, Flow dir, out string warning)
        {
            warning = null;
            if (!Unlocked) return ConceptGames.ConceptServices.Input.Fill("Buy the Soot line licence first ({Shortcuts/Upgrades})");
            if (!InGrid(c, r)) return "Aim at the front roof slope";
            if (IsStack(c, r)) return "That's the chimney stack";
            if (pieces[c, r] != null) return ConceptGames.ConceptServices.Input.Fill("Something is already here ({Build/Remove} on the piece to remove it)");
            if (kind == PieceKind.Downpipe && r != Rows - 1) return "Downpipes go in the gutter (the bottom row)";
            if (kind == PieceKind.Chute && r == Rows - 1 && dir == Flow.Down) return "That would tip bags over the gutter: use a downpipe";
            if (eco.Coins < CostOf(kind)) return "Need $" + CostOf(kind);
            if (kind == PieceKind.Downpipe && world.CartUnder(c) == null) warning = "No cart below: bags will burst on the pavement";
            else if (kind == PieceKind.Chute)
            {
                var st = Step(dir);
                if (IsStack(c + st.x, r + st.y)) warning = "Points into a chimney stack: bags will tumble off";
            }
            return null;
        }

        public bool Place(PieceKind kind, int c, int r, Flow dir)
        {
            if (CanPlace(kind, c, r, dir, out _) != null) return false;
            eco.Spend(CostOf(kind));
            Spawn(kind, c, r, dir);
            if (kind == PieceKind.Downpipe) Pipes++; else Chutes++;
            Changed?.Invoke();
            return true;
        }

        SootPiece Spawn(PieceKind kind, int c, int r, Flow dir)
        {
            var go = BuildVisual(kind, dir, c, r, null);
            var p = go.AddComponent<SootPiece>();
            p.C = c; p.R = r; p.Kind = kind; p.Dir = dir;
            if (kind == PieceKind.Downpipe) p.Pipe = BuildPipe(go.transform, c, null);
            pieces[c, r] = p;
            return p;
        }

        /// <summary>Turns an existing chute to a new direction (free).</summary>
        public bool Redirect(int c, int r, Flow dir)
        {
            var p = At(c, r);
            if (p == null || p.Kind != PieceKind.Chute || p.Dir == dir) return false;
            if (r == Rows - 1 && dir == Flow.Down) return false;
            pieces[c, r] = null;
            Destroy(p.gameObject);
            Spawn(PieceKind.Chute, c, r, dir);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes a piece and refunds it in full.</summary>
        public bool Remove(int c, int r)
        {
            var p = At(c, r);
            if (p == null) return false;
            eco.Grant(CostOf(p.Kind));
            if (p.Kind == PieceKind.Downpipe) Pipes--; else Chutes--;
            pieces[c, r] = null;
            Destroy(p.gameObject);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Rebuilds downpipe legs (a new cart turned up, so some pipes now end over a cart).</summary>
        public void RefreshPipes()
        {
            foreach (var p in pieces)
                if (p != null && p.Kind == PieceKind.Downpipe)
                {
                    if (p.Pipe != null) Destroy(p.Pipe.gameObject);
                    p.Pipe = BuildPipe(p.transform, p.C, null);
                }
        }

        // ------------------------------------------------------------------ visuals
        GameObject BuildVisual(PieceKind kind, Flow dir, int c, int r, Material ghost)
        {
            var root = new GameObject(kind == PieceKind.Chute ? "Chute" : "Downpipe");
            root.transform.SetParent(transform, false);
            root.transform.position = CellPos(c, r);
            root.transform.rotation = Quaternion.LookRotation(kind == PieceKind.Chute ? FlowDir(dir) : RoofGeo.DownFront, RoofGeo.NormalFront);
            var t = root.transform;
            if (kind == PieceKind.Chute)
            {
                Make.Prim(PrimitiveType.Cube, "Base", t, new Vector3(0, 0.02f, 0), new Vector3(0.44f, 0.04f, 0.5f), ghost ?? wood);
                Make.Prim(PrimitiveType.Cube, "SideL", t, new Vector3(-0.21f, 0.07f, 0), new Vector3(0.03f, 0.1f, 0.5f), ghost ?? wood);
                Make.Prim(PrimitiveType.Cube, "SideR", t, new Vector3(0.21f, 0.07f, 0), new Vector3(0.03f, 0.1f, 0.5f), ghost ?? wood);
                var a = Make.Prim(PrimitiveType.Cube, "ArrowL", t, new Vector3(-0.055f, 0.045f, 0.08f), new Vector3(0.025f, 0.012f, 0.17f), ghost ?? arrow);
                a.transform.localRotation = Quaternion.Euler(0, 45f, 0);
                a = Make.Prim(PrimitiveType.Cube, "ArrowR", t, new Vector3(0.055f, 0.045f, 0.08f), new Vector3(0.025f, 0.012f, 0.17f), ghost ?? arrow);
                a.transform.localRotation = Quaternion.Euler(0, -45f, 0);
            }
            else
            {
                Make.Prim(PrimitiveType.Cube, "Hopper", t, new Vector3(0, 0.08f, 0), new Vector3(0.46f, 0.16f, 0.46f), ghost ?? lead);
                Make.Prim(PrimitiveType.Cube, "Mouth", t, new Vector3(0, 0.161f, 0), new Vector3(0.36f, 0.005f, 0.36f), ghost ?? iron);
                // elbow from the hopper over the eaves to the top of the vertical pipe
                var from = CellPos(c, r) + RoofGeo.NormalFront * 0.05f;
                var to = new Vector3(c * Cell, 6.62f, -4.48f);
                var elbow = Make.Prim(PrimitiveType.Cylinder, "Elbow", transform, (from + to) * 0.5f,
                    new Vector3(0.12f, Vector3.Distance(from, to) * 0.5f, 0.12f), ghost ?? lead);
                elbow.transform.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
                elbow.transform.SetParent(t, true);
            }
            if (ghost == null)
            {
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.07f, 0);
                col.size = new Vector3(0.48f, 0.14f, 0.5f);
            }
            return root;
        }

        Transform BuildPipe(Transform piece, int c, Material ghost)
        {
            var cart = world.CartUnder(c);
            float x = c * Cell;
            float bottom = cart != null ? 1.75f : 0.35f;
            var leg = new GameObject("PipeLeg").transform;
            leg.SetParent(transform, false);
            Make.Prim(PrimitiveType.Cylinder, "Pipe", leg, new Vector3(x, (6.62f + bottom) * 0.5f, -4.48f),
                new Vector3(0.12f, (6.62f - bottom) * 0.5f, 0.12f), ghost ?? lead);
            for (float y = 1.2f; y < 6.4f; y += 1.6f)
                if (y > bottom + 0.2f)
                    Make.Prim(PrimitiveType.Cube, "Bracket", leg, new Vector3(x, y, -4.32f), new Vector3(0.05f, 0.05f, 0.34f), ghost ?? iron);
            var shoe = Make.Prim(PrimitiveType.Cylinder, "Shoe", leg, new Vector3(x, bottom - 0.08f, -4.6f),
                new Vector3(0.12f, 0.14f, 0.12f), ghost ?? lead);
            shoe.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            leg.SetParent(piece, true);
            return leg;
        }

        GameObject ghostGo;
        PieceKind ghostKind;
        Flow ghostDir;
        int ghostC = -1, ghostR = -1;
        Material ghostMatNow;

        /// <summary>Shows a see-through preview of a piece (green: fine, amber: warning, red: not allowed).</summary>
        public void ShowGhost(PieceKind kind, Flow dir, int c, int r, bool ok, bool warn)
        {
            var mat = !ok ? ghostBad : warn ? ghostWarn : ghostOk;
            if (ghostGo != null && ghostKind == kind && ghostDir == dir && ghostC == c && ghostR == r && ghostMatNow == mat) return;
            HideGhost();
            ghostKind = kind; ghostDir = dir; ghostC = c; ghostR = r; ghostMatNow = mat;
            ghostGo = BuildVisual(kind, dir, c, r, mat);
            if (kind == PieceKind.Downpipe) BuildPipe(ghostGo.transform, c, mat);
        }

        public void HideGhost()
        {
            if (ghostGo != null) Destroy(ghostGo);
            ghostGo = null;
            ghostC = ghostR = -1;
        }

        /// <summary>Build-mode overlay: machine spouts (blue) and the gutter stretch above each cart (green).</summary>
        public void SetOverlay(bool on)
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null;
            if (!on) return;
            overlay = new GameObject("LineOverlay").transform;
            overlay.SetParent(transform, false);
            foreach (var ch in world.Chimneys)
            {
                if (!ch.Unlocked) continue;
                var port = PortOf(ch.Index);
                var plate = Make.Prim(PrimitiveType.Cube, "Port", overlay, Vector3.zero, new Vector3(0.46f, 0.01f, 0.46f), portMat);
                plate.transform.position = CellPos(port.x, port.y) + RoofGeo.NormalFront * 0.01f;
                plate.transform.rotation = Quaternion.LookRotation(RoofGeo.DownFront, RoofGeo.NormalFront);
            }
            foreach (var cart in world.Carts)
            {
                if (!cart.Active) continue;
                for (int c = cart.ColMin; c <= cart.ColMax; c++)
                {
                    var plate = Make.Prim(PrimitiveType.Cube, "CartZone", overlay, Vector3.zero, new Vector3(0.46f, 0.01f, 0.46f), cartZoneMat);
                    plate.transform.position = CellPos(c, Rows - 1) + RoofGeo.NormalFront * 0.01f;
                    plate.transform.rotation = Quaternion.LookRotation(RoofGeo.DownFront, RoofGeo.NormalFront);
                }
            }
        }

        // ------------------------------------------------------------------ bags
        public bool CanEmit(Vector2Int cell) => At(cell.x, cell.y) != null && occ[cell.x, cell.y] == null;

        /// <summary>A machine drops a bag from its spout onto a cell. Returns false if the cell has no piece or is busy.</summary>
        public bool Emit(Vector2Int cell, float units, Vector3 spout)
        {
            if (!CanEmit(cell)) return false;
            var go = Make.Prim(PrimitiveType.Sphere, "SootBag", transform, spout, new Vector3(0.3f, 0.26f, 0.3f), bagMat);
            Make.Prim(PrimitiveType.Cylinder, "Tie", go.transform, new Vector3(0, 0.5f, 0), new Vector3(0.3f, 0.25f, 0.3f), iron);
            var b = new Bag { Units = units, C = cell.x, R = cell.y, Go = go.transform };
            occ[cell.x, cell.y] = b;
            FollowPath(b, new List<Vector3> { spout, Rest(cell.x, cell.y) }, 4f, null);
            bags.Add(b);
            return true;
        }

        static Vector3 Rest(int c, int r) => CellPos(c, r) + RoofGeo.NormalFront * 0.16f;

        void FollowPath(Bag b, List<Vector3> path, float speed, Action done)
        {
            b.Path = path;
            b.PathIndex = 1;
            b.PathSpeed = speed;
            b.OnPathDone = done;
        }

        void Update()
        {
            if (bags.Count == 0) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < bags.Count; i++)
            {
                var b = bags[i];
                if (b.Done) continue;
                if (b.Path != null)
                {
                    var target = b.Path[b.PathIndex];
                    b.Go.position = Vector3.MoveTowards(b.Go.position, target, b.PathSpeed * dt);
                    if ((b.Go.position - target).sqrMagnitude < 0.0001f)
                    {
                        b.PathIndex++;
                        if (b.PathIndex >= b.Path.Count)
                        {
                            var done = b.OnPathDone;
                            b.Path = null;
                            done?.Invoke();
                        }
                    }
                    continue;
                }
                if (b.Moving)
                {
                    b.T += dt * Speed;
                    b.Go.position = Vector3.Lerp(Rest(b.C, b.R), Rest(b.ToC, b.ToR), Mathf.Clamp01(b.T));
                    if (b.T >= 1f)
                    {
                        occ[b.C, b.R] = null;
                        b.C = b.ToC; b.R = b.ToR;
                        b.Moving = false;
                    }
                    continue;
                }

                // resting on a cell: decide where to go next
                var p = pieces[b.C, b.R];
                if (p == null) { Tumble(b, "slid off the roof at " + HouseAt(b.C * Cell)); continue; }
                if (p.Kind == PieceKind.Downpipe) { DropDownPipe(b); continue; }
                var st = Step(p.Dir);
                int nc = b.C + st.x, nr = b.R + st.y;
                var np = InGrid(nc, nr) ? pieces[nc, nr] : null;
                if (np == null) { Tumble(b, "ran off the end of a chute at " + HouseAt(b.C * Cell)); continue; }
                if (np.Kind == PieceKind.Chute)
                {
                    var ns = Step(np.Dir);
                    if (nc + ns.x == b.C && nr + ns.y == b.R) { b.Jammed = true; continue; }   // head-on chutes
                }
                if (occ[nc, nr] != null) { b.Jammed = true; continue; }
                b.Jammed = false;
                occ[nc, nr] = b;
                b.ToC = nc; b.ToR = nr;
                b.T = 0f;
                b.Moving = true;
            }
            bags.RemoveAll(x => x.Done);
        }

        void Tumble(Bag b, string why)
        {
            occ[b.C, b.R] = null;
            float x = b.Go.position.x;
            var edge = RoofGeo.FrontPoint(x, RoofGeo.SlopeLen + RoofGeo.Overhang) + RoofGeo.NormalFront * 0.15f;
            var ground = new Vector3(x, 0.3f, -4.9f);
            FollowPath(b, new List<Vector3> { b.Go.position, edge, ground }, 5f, () =>
            {
                BagsLost++;
                Lost?.Invoke(ground, "A soot bag " + why + ".");
                Kill(b);
            });
        }

        void DropDownPipe(Bag b)
        {
            occ[b.C, b.R] = null;
            float x = b.C * Cell;
            var cart = world.CartUnder(b.C);
            var top = new Vector3(x, 6.6f, -4.48f);
            var path = new List<Vector3> { b.Go.position, top };
            if (cart != null)
            {
                path.Add(new Vector3(x, 1.75f, -4.48f));
                path.Add(new Vector3(x, cart.transform.position.y + 1.0f, -4.85f));
            }
            else path.Add(new Vector3(x, 0.3f, -4.6f));
            FollowPath(b, path, 7f, () =>
            {
                var at = b.Go.position;
                if (cart != null)
                {
                    int coins = eco.SellDirect(b.Units, 1f);
                    BagsShipped++;
                    Earned += coins;
                    cart.Receive(b.Units);
                    Sold?.Invoke(coins, at);
                }
                else
                {
                    BagsLost++;
                    Lost?.Invoke(at, "A soot bag burst on the pavement: no cart under the downpipe at " + HouseAt(x) + ".");
                }
                Kill(b);
            });
        }

        void Kill(Bag b)
        {
            b.Done = true;
            if (b.Go != null) Destroy(b.Go.gameObject);
        }

        // ------------------------------------------------------------------ debug
        /// <summary>Lays a working line for a chimney: straight down from its spout, then along the gutter to the nearest cart.</summary>
        public void DebugAutoRoute(int chimney)
        {
            var port = PortOf(chimney);
            MerchantCart best = null;
            foreach (var cart in world.Carts)
                if (cart.Active && (best == null || Mathf.Abs(cart.CentreX - port.x * Cell) < Mathf.Abs(best.CentreX - port.x * Cell))) best = cart;
            if (best == null) return;
            int target = Mathf.Clamp(port.x, best.ColMin, best.ColMax);
            eco.Grant(5000);
            for (int r = port.y; r < Rows - 1; r++) Place(PieceKind.Chute, port.x, r, Flow.Down);
            if (target == port.x) { Place(PieceKind.Downpipe, port.x, Rows - 1, Flow.Down); return; }
            var dir = target > port.x ? Flow.Right : Flow.Left;
            int step = target > port.x ? 1 : -1;
            for (int c = port.x; c != target; c += step) Place(PieceKind.Chute, c, Rows - 1, dir);
            Place(PieceKind.Downpipe, target, Rows - 1, Flow.Down);
        }
    }
}
