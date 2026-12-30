using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>
    /// What the player does with the crosshair. Sweep mode: hold Use to scrub soot within rod reach or press it on finds,
    /// Interact for the hopper, chimneys and machines. Build mode: lay chutes and downpipes for the soot line;
    /// drag to paint a line (each previous chute turns to point at the next cell).
    /// </summary>
    public class PlayerTool : MonoBehaviour
    {
        public bool BuildMode { get; private set; }
        public PieceKind Selected { get; private set; } = PieceKind.Chute;
        public Flow Dir { get; private set; } = Flow.Down;
        public string Prompt { get; private set; } = "";
        /// <summary>Whose key stands in front of the prompt, for example "Gameplay/Interact". Null for none.</summary>
        public string PromptAction { get; private set; }
        public string SubPrompt { get; private set; } = "";
        public bool Highlight { get; private set; }
        public float GaugeLevel { get; private set; }
        public bool Scrubbing { get; private set; }
        public float Reach => g.Upgrades.Value(RoofUpgrade.Rods) + 1.2f;

        const string InteractAction = "Gameplay/Interact", UseAction = "Gameplay/Use";
        RooftopsGame g;
        RooftopsInput input;
        Camera cam;
        Transform hand, rodVis, brushVis;
        float gaugeTimer;
        Vector3 probe;
        bool dragging;
        int lastC = -1, lastR = -1;

        public void Init(RooftopsGame game, Camera camera, RooftopsInput input)
        {
            this.input = input;
            g = game;
            cam = camera;
            var wood = GameAssets.Lit(new Color(0.55f, 0.38f, 0.24f), "wood", 1, 1, 0.3f);
            var bristle = GameAssets.Lit(new Color(0.08f, 0.07f, 0.07f), null, 1, 1, 0.1f);
            var steel = GameAssets.Lit(new Color(0.5f, 0.5f, 0.54f), null, 1, 1, 0.6f, 0.8f);
            hand = new GameObject("Hand").transform;
            hand.SetParent(cam.transform, false);
            hand.localPosition = new Vector3(0.3f, -0.3f, 0.5f);
            hand.localRotation = Quaternion.Euler(62f, -12f, 0f);
            Make.Prim(PrimitiveType.Cylinder, "Handle", hand, Vector3.zero, new Vector3(0.035f, 0.22f, 0.035f), wood);
            Make.Prim(PrimitiveType.Cylinder, "Ferrule", hand, new Vector3(0, 0.23f, 0), new Vector3(0.05f, 0.02f, 0.05f), steel);
            Make.Prim(PrimitiveType.Sphere, "Brush", hand, new Vector3(0, 0.29f, 0), new Vector3(0.13f, 0.07f, 0.13f), bristle);
            foreach (var r in hand.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            rodVis = Make.Prim(PrimitiveType.Cylinder, "Rod", transform, Vector3.zero, Vector3.one, wood).transform;
            brushVis = new GameObject("BrushHead").transform;
            brushVis.SetParent(transform, false);
            Make.Prim(PrimitiveType.Cylinder, "Disc", brushVis, Vector3.zero, new Vector3(1f, 0.04f, 1f), bristle);
            for (int i = 0; i < 4; i++)
                Make.Prim(PrimitiveType.Cube, "Tuft", brushVis, new Vector3(0, 0.03f, 0), new Vector3(1.05f, 0.05f, 0.08f), bristle)
                    .transform.localRotation = Quaternion.Euler(0, i * 45f, 0);
            rodVis.gameObject.SetActive(false);
            brushVis.gameObject.SetActive(false);
        }

        public void ExitBuild()
        {
            if (!BuildMode) return;
            BuildMode = false;
            g.Line.SetOverlay(false);
            g.Line.HideGhost();
            dragging = false;
        }

        public void ToggleBuild()
        {
            if (BuildMode) { ExitBuild(); return; }
            if (!g.Line.Unlocked)
            {
                RooftopsGame.Toast(Keys("Buy the Soot line licence in the upgrades ({Shortcuts/Upgrades}) to lay chutes."), ConceptGames.ToastKind.Info);
                return;
            }
            BuildMode = true;
            g.Line.SetOverlay(true);
            hand.gameObject.SetActive(false);
            rodVis.gameObject.SetActive(false);
            brushVis.gameObject.SetActive(false);
        }

        void Update()
        {
            Prompt = ""; PromptAction = null; SubPrompt = ""; Highlight = false; Scrubbing = false;
            if (g.InputBlocked || g.Phase == RoofPhase.Title)
            {
                g.Audio.SetBrush(0f, 1f);
                rodVis.gameObject.SetActive(false);
                brushVis.gameObject.SetActive(false);
                if (BuildMode) g.Line.HideGhost();
                return;
            }
            if (input.BuildPressed || BuildMode && input.LeavePressed) ToggleBuild();
            if (input.HeadlampPressed) g.Player.Headlamp.enabled = !g.Player.Headlamp.enabled;
            hand.gameObject.SetActive(!BuildMode);
            if (BuildMode) UpdateBuild(); else UpdateSweep();
            UpdateGauge();
        }

        // ------------------------------------------------------------------ sweep mode
        void UpdateSweep()
        {
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            bool showRod = false;
            probe = cam.transform.position + cam.transform.forward;
            if (Physics.Raycast(ray, out var hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float d = hit.distance;
                var hopper = hit.collider.GetComponentInParent<SellHopper>();
                var part = hit.collider.GetComponent<ChimneyPart>();
                var find = hit.collider.GetComponent<FindItem>();
                var owner = hit.collider.transform.parent != null ? hit.collider.transform.parent.GetComponent<Chimney>() : null;
                if (hopper != null && d <= 3.2f)
                {
                    bool any = g.Economy.Sack > 0.5f;
                    if (any) Ask(InteractAction, "Sell your sack   +$" + g.Economy.SackWorth);
                    else Prompt = "Sell hopper (your sack is empty)";
                    SubPrompt = "$" + g.Economy.Price.ToString("0.##") + " per soot";
                    Highlight = any;
                    if (any && input.InteractPressed) g.SellSack();
                }
                else if (part != null && d <= 3.6f) InteractChimney(part);
                else if (find != null && !find.Collected)
                {
                    if (d <= Reach)
                    {
                        Ask(UseAction, "Grab the " + find.Title.ToLower());
                        SubPrompt = "Worth about $" + find.Value;
                        Highlight = true;
                        showRod = true;
                        ShowRod(hit, false);
                        if (input.UsePressed) g.CollectFind(find);
                    }
                    else Prompt = "Something glints down there, out of reach";
                }
                else if (owner != null && owner.TryGetBlock(hit.collider, out var block))
                {
                    probe = hit.point;
                    SubPrompt = Chimney.TierName[block.Tier] + "   " + owner.Address + "   " +
                                Mathf.FloorToInt(owner.CleanFraction * 100f) + "% clean";
                    if (d > Reach)
                    {
                        Prompt = "Out of reach: your rods stretch " + g.Upgrades.Value(RoofUpgrade.Rods).ToString("0.0") + " m";
                        SubPrompt = Keys("Buy Extension rods ({Shortcuts/Upgrades}) to sweep deeper");
                    }
                    else if (g.Economy.SackFull)
                    {
                        Prompt = "Your sack is full!";
                        SubPrompt = "Sell it at the hopper on the scaffold, or let machines do the hauling";
                        showRod = true;
                        ShowRod(hit, false);
                    }
                    else
                    {
                        Highlight = true;
                        showRod = true;
                        Scrubbing = input.UseHeld;
                        if (Scrubbing)
                        {
                            float power = g.Upgrades.Value(RoofUpgrade.Bristles);
                            owner.Scrub(hit.point, g.Upgrades.Value(RoofUpgrade.Brush), power, Time.deltaTime, null);
                        }
                        else Ask(UseAction, "Hold to sweep");
                        ShowRod(hit, Scrubbing);
                    }
                }
            }
            if (!showRod)
            {
                rodVis.gameObject.SetActive(false);
                brushVis.gameObject.SetActive(false);
            }
            g.Audio.SetBrush(Scrubbing ? 1f : 0f, 0.9f + Random.value * 0.05f);
        }

        void ShowRod(RaycastHit hit, bool spin)
        {
            var from = hand.position + hand.up * 0.2f;
            var to = hit.point + hit.normal * 0.03f;
            rodVis.gameObject.SetActive(true);
            rodVis.position = (from + to) * 0.5f;
            rodVis.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
            rodVis.localScale = new Vector3(0.03f, Vector3.Distance(from, to) * 0.5f, 0.03f);
            brushVis.gameObject.SetActive(true);
            brushVis.position = to;
            float size = g.Upgrades.Value(RoofUpgrade.Brush) * 1.4f;
            brushVis.localScale = new Vector3(size, size, size);
            var spinAngle = spin ? Time.time * 900f : 0f;
            brushVis.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, spinAngle, 0f);
        }

        void InteractChimney(ChimneyPart part)
        {
            var ch = part.Chimney;
            bool e = input.InteractPressed;
            if (part.IsMachine && ch.Machine != null)
            {
                var m = ch.Machine;
                if (m.Bin > 0.5f)
                {
                    Ask(InteractAction, "Empty the machine bin into your sack   (" + Mathf.RoundToInt(m.Bin) + " soot)");
                    Highlight = true;
                    if (e) g.EmptyMachine(m);
                }
                else if (ch.Remaining == 0)
                {
                    Ask(InteractAction, "Pick up the machine (this flue is clean)");
                    Highlight = true;
                    if (e) g.PickUpMachine(m);
                }
                else Prompt = "Rotary machine, digging";
                SubPrompt = m.Stalled ? Keys("Bin full, so it has stalled. Lay a chute under its spout ({Gameplay/Build}) or empty it.")
                    : m.Connected ? "Spout feeds the soot line: bags ship themselves"
                    : g.Line.Unlocked ? "No chute under the spout yet: soot piles up in the bin"
                    : Keys("Bin fills up. Empty it by hand, or buy the Soot line ({Shortcuts/Upgrades}).");
                return;
            }
            if (!ch.Unlocked)
            {
                bool afford = g.Economy.Coins >= ch.ContractCost;
                Ask(InteractAction, "Take the contract for " + ch.Address + "   ($" + ch.ContractCost + ")");
                SubPrompt = "Flue " + (ch.D * ch.Cell).ToString("0.0") + " m deep   soot worth x" + ch.ValueMult.ToString("0.#") +
                            (afford ? "" : "   (not enough coins)");
                Highlight = afford;
                if (e) g.TryBuyContract(ch);
                return;
            }
            Prompt = ch.Address + "   " + Mathf.FloorToInt(ch.CleanFraction * 100f) + "% clean   finds left: " + ch.FindsLeft;
            if (ch.Machine == null && ch.Remaining > 0)
            {
                if (g.MachinesFree > 0)
                {
                    Ask(InteractAction, "Install a rotary machine   (" + g.MachinesFree + " free)");
                    SubPrompt = ch.Address + "   " + Mathf.FloorToInt(ch.CleanFraction * 100f) + "% clean";
                    Highlight = true;
                    if (e) g.TryInstallMachine(ch);
                }
                else if (g.MachinesOwned > 0) SubPrompt = "All your machines are busy";
                else SubPrompt = Keys("Rotary machines ({Shortcuts/Upgrades}) sweep a chimney for you");
            }
        }

        // ------------------------------------------------------------------ build mode
        void UpdateBuild()
        {
            if (input.ChutePressed) Selected = PieceKind.Chute;
            if (input.DownpipePressed) Selected = PieceKind.Downpipe;
            if (input.OtherPiecePressed) Selected = Selected == PieceKind.Chute ? PieceKind.Downpipe : PieceKind.Chute;
            if (input.RotatePressed) Dir = Dir == Flow.Down ? Flow.Right : Dir == Flow.Right ? Flow.Left : Flow.Down;
            if (!input.UseHeld) dragging = false;

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (!Physics.Raycast(ray, out var hit, 7.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                g.Line.HideGhost();
                Prompt = "Aim at the street-side roof slope";
                return;
            }

            var piece = hit.collider.GetComponentInParent<SootPiece>();
            if (piece != null)
            {
                g.Line.HideGhost();
                int refund = SootLine.CostOf(piece.Kind);
                Prompt = piece.Kind == PieceKind.Chute ? "Chute, pointing " + DirName(piece.Dir) : "Downpipe" +
                         (g.World.CartUnder(piece.C) != null ? " (over the cart)" : " (no cart below!)");
                SubPrompt = Keys("{Build/Remove}: remove (+$" + refund + ")" + (piece.Kind == PieceKind.Chute ? "   {Gameplay/Use}: point it " + DirName(Dir) : ""));
                Highlight = true;
                if (input.RemovePressed) { g.Line.Remove(piece.C, piece.R); g.Audio.Play("click", 0.6f, 0.05f, 0.8f); return; }
                if (input.UsePressed && piece.Kind == PieceKind.Chute)
                {
                    if (g.Line.Redirect(piece.C, piece.R, Dir)) g.Audio.Play("click", 0.5f, 0.05f, 1.2f);
                    dragging = true; lastC = piece.C; lastR = piece.R;
                }
                else if (dragging && input.UseHeld) DragTo(piece.C, piece.R, false);
                return;
            }

            var roof = hit.collider.GetComponent<RoofSurface>();
            if (roof == null || !roof.Front || !SootLine.CellFromPoint(hit.point, out int c, out int r))
            {
                g.Line.HideGhost();
                Prompt = "Chutes go on the street-side slope (the merchant is down there)";
                return;
            }
            if (dragging && input.UseHeld && (c != lastC || r != lastR))
            {
                DragTo(c, r, true);
                return;
            }
            string reason = g.Line.CanPlace(Selected, c, r, Dir, out string warning);
            g.Line.ShowGhost(Selected, Dir, c, r, reason == null, warning != null);
            Prompt = (Selected == PieceKind.Chute ? "Chute, pointing " + DirName(Dir) : "Downpipe") + "   $" + SootLine.CostOf(Selected);
            SubPrompt = reason ?? warning ?? (Selected == PieceKind.Chute ? Keys("{Gameplay/Use} place (keep holding to lay a line)   {Build/Rotate} rotate") : Keys("{Gameplay/Use} place over a green cart zone"));
            Highlight = reason == null;
            if (input.UsePressed && reason == null && g.Line.Place(Selected, c, r, Dir))
            {
                g.Audio.Play("click", 0.6f, 0.05f, 1f);
                dragging = Selected == PieceKind.Chute;
                lastC = c; lastR = r;
            }
        }

        /// <summary>Dragging into a neighbouring cell turns the last chute toward it and lays the next one.</summary>
        void DragTo(int c, int r, bool placeHere)
        {
            int dc = c - lastC, dr = r - lastR;
            if (Mathf.Abs(dc) + Mathf.Abs(dr) != 1) { lastC = c; lastR = r; return; }   // skipped cells: carry on from here
            if (dr < 0) { Prompt = "Soot doesn't slide uphill"; return; }
            var nd = dr == 1 ? Flow.Down : dc > 0 ? Flow.Right : Flow.Left;
            g.Line.Redirect(lastC, lastR, nd);
            if (placeHere)
            {
                var flow = nd;
                // the gutter row can't point down: guess sideways, the next drag step fixes it
                if (r == SootLine.Rows - 1 && flow == Flow.Down) flow = Dir == Flow.Left ? Flow.Left : Flow.Right;
                if (g.Line.Place(PieceKind.Chute, c, r, flow)) g.Audio.Play("click", 0.5f, 0.05f, 1.1f);
            }
            if (nd != Flow.Down) Dir = nd;
            lastC = c; lastR = r;
        }

        void Ask(string action, string text)
        {
            PromptAction = action;
            Prompt = text;
        }

        static string Keys(string text) => ConceptGames.ConceptServices.Input.Fill(text);

        static string DirName(Flow f) => f == Flow.Down ? "down-slope" : f == Flow.Right ? "right" : "left";

        // ------------------------------------------------------------------ draught gauge
        void UpdateGauge()
        {
            float range = g.Upgrades.Value(RoofUpgrade.Gauge);
            if (range <= 0f) { GaugeLevel = 0f; return; }
            float best = float.PositiveInfinity;
            foreach (var ch in g.World.Chimneys)
                if (ch.Built) best = Mathf.Min(best, ch.NearestFindDistance(probe));
            GaugeLevel = Mathf.Clamp01(1f - best / range);
            if (GaugeLevel <= 0f) return;
            gaugeTimer -= Time.deltaTime;
            if (gaugeTimer <= 0f)
            {
                g.Audio.Play("tick", 0.25f + GaugeLevel * 0.45f, 0f, 1f + GaugeLevel * 0.8f);
                gaugeTimer = Mathf.Lerp(1.1f, 0.09f, GaugeLevel);
            }
        }
    }
}
