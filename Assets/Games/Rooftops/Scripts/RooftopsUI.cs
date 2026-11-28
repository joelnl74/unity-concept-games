using System.Collections.Generic;
using System.Text;
using ConceptGames;
using UnityEngine;
using UnityEngine.UI;

namespace CleanTheFlue.Rooftops
{
    /// <summary>HUD, upgrade shop, title and win panels, and floating coin popups.</summary>
    public class RooftopsUI : MonoBehaviour
    {
        RooftopsGame g;
        RectTransform root, hud, shop, title, win;
        Text coins, sackText, toolText, prompt, sub, chimneys, lineText, controls, buildBar, gaugeText, winStats, shopCoins;
        RectTransform sackFill, gaugeFill, gaugeRoot, lineRoot, buildRoot;
        Image crosshair;

        class Row { public RoofUpgrade Id; public Text Name, Info, Locked; public Button Buy; }
        readonly List<Row> rows = new List<Row>();

        class Pop { public RectTransform Rt; public Text T; public Vector3 World; public float Age; }
        readonly List<Pop> pops = new List<Pop>();

        public bool ShopOpen => shop != null && shop.gameObject.activeSelf;
        public bool WinOpen => win != null && win.gameObject.activeSelf;
        public bool TitleOpen => title != null && title.gameObject.activeSelf;

        public void Init(RooftopsGame game)
        {
            g = game;
            var canvas = UIKit.Canvas("RooftopsCanvas", transform, 10);
            root = canvas.GetComponent<RectTransform>();
            hud = UIKit.Layer("HUD", root);
            BuildHud();
            BuildShop();
            BuildTitle();
            BuildWin();
        }

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            var dot = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(hud, false);
            UIKit.Place(dot.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            crosshair = dot.GetComponent<Image>();
            crosshair.sprite = UIKit.Round;
            crosshair.raycastTarget = false;

            var stats = UIKit.Panel("Stats", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 156), UIKit.PanelBg);
            coins = UIKit.Label("Coins", stats, "$0", 40, UIKit.Gold, new Vector2(20, -10), new Vector2(390, 50), TextAnchor.MiddleLeft, true);
            UIKit.Bar("Sack", stats, new Vector2(20, -66), new Vector2(390, 26), new Color(0.55f, 0.42f, 0.3f), out sackFill);
            sackText = UIKit.Label("SackText", stats, "", 18, UIKit.Cream, new Vector2(20, -66), new Vector2(390, 26), TextAnchor.MiddleCenter, true);
            toolText = UIKit.Label("Tool", stats, "", 18, UIKit.Dim, new Vector2(20, -100), new Vector2(400, 48), TextAnchor.UpperLeft);

            var list = UIKit.Panel("Chimneys", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(470, 230), UIKit.PanelBg);
            UIKit.Label("Head", list, "THE TERRACE", 18, UIKit.Dim, new Vector2(18, -10), new Vector2(430, 26), TextAnchor.MiddleLeft, true);
            chimneys = UIKit.Label("List", list, "", 19, UIKit.Cream, new Vector2(18, -40), new Vector2(440, 186), TextAnchor.UpperLeft);
            chimneys.supportRichText = true;

            prompt = UIKit.Label("Prompt", hud, "", 28, UIKit.Cream, Vector2.zero, new Vector2(1200, 40), TextAnchor.MiddleCenter, true);
            UIKit.Place(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 190), new Vector2(1200, 40));
            sub = UIKit.Label("Sub", hud, "", 20, UIKit.Dim, Vector2.zero, new Vector2(1200, 30), TextAnchor.MiddleCenter);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 160), new Vector2(1200, 30));

            gaugeRoot = UIKit.Panel("Gauge", hud, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 64), new Vector2(300, 76), UIKit.PanelBg);
            gaugeText = UIKit.Label("Label", gaugeRoot, "DRAUGHT GAUGE", 16, UIKit.Dim, new Vector2(16, -6), new Vector2(270, 24), TextAnchor.MiddleLeft, true);
            UIKit.Bar("Bar", gaugeRoot, new Vector2(16, -36), new Vector2(268, 22), UIKit.Gold, out gaugeFill);

            lineRoot = UIKit.Panel("Line", hud, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 64), new Vector2(470, 108), UIKit.PanelBg);
            UIKit.Label("Head", lineRoot, "SOOT LINE", 16, UIKit.Dim, new Vector2(18, -6), new Vector2(430, 24), TextAnchor.MiddleLeft, true);
            lineText = UIKit.Label("Text", lineRoot, "", 18, UIKit.Cream, new Vector2(18, -30), new Vector2(440, 76), TextAnchor.UpperLeft);
            lineText.supportRichText = true;

            buildRoot = UIKit.Panel("BuildBar", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 236), new Vector2(1060, 56),
                new Color(0.2f, 0.14f, 0.06f, 0.9f));
            buildBar = UIKit.Label("Text", buildRoot, "", 21, UIKit.Cream, new Vector2(16, 0), new Vector2(1030, 56), TextAnchor.MiddleCenter, true);
            buildBar.supportRichText = true;

            controls = UIKit.Label("Controls", hud, "", 17, new Color(1f, 1f, 1f, 0.55f), Vector2.zero, new Vector2(1600, 26), TextAnchor.MiddleCenter);
            UIKit.Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(1600, 26));
        }

        public void ToggleHud() => hud.gameObject.SetActive(!hud.gameObject.activeSelf);

        // ------------------------------------------------------------------ shop
        void BuildShop()
        {
            shop = UIKit.Layer("Shop", root, new Color(0, 0, 0, 0.55f));
            var panel = UIKit.Panel("Panel", shop, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080, 800), UIKit.PanelSolid);
            UIKit.Label("Title", panel, "UPGRADES", 34, UIKit.Gold, new Vector2(30, -18), new Vector2(500, 46), TextAnchor.MiddleLeft, true);
            shopCoins = UIKit.Label("Coins", panel, "", 28, UIKit.Gold, new Vector2(560, -18), new Vector2(490, 46), TextAnchor.MiddleRight, true);
            float y = -84;
            foreach (var def in g.Upgrades.Defs)
            {
                var row = new Row { Id = def.Id };
                UIKit.Box("RowBg", panel, new Vector2(20, y), new Vector2(1040, 70), UIKit.Card);
                row.Name = UIKit.Label("Name", panel, def.Name, 23, UIKit.Cream, new Vector2(36, y - 4), new Vector2(380, 32), TextAnchor.MiddleLeft, true);
                UIKit.Label("Blurb", panel, def.Blurb, 16, UIKit.Dim, new Vector2(36, y - 36), new Vector2(560, 28), TextAnchor.MiddleLeft);
                row.Info = UIKit.Label("Info", panel, "", 19, UIKit.Cream, new Vector2(600, y - 4), new Vector2(240, 62), TextAnchor.MiddleLeft);
                var id = def.Id;
                row.Buy = UIKit.Button("Buy", panel, "", new Vector2(856, y - 9), new Vector2(190, 52), UIKit.ButtonWarm, () => g.TryBuyUpgrade(id), 22);
                row.Locked = UIKit.Label("Locked", panel, "", 15, UIKit.Bad, new Vector2(600, y - 46), new Vector2(440, 22), TextAnchor.MiddleLeft);
                rows.Add(row);
                y -= 76;
            }
            UIKit.Label("Hint", panel, "Tab or Esc to close", 18, UIKit.Dim, new Vector2(30, -762), new Vector2(1020, 30), TextAnchor.MiddleCenter);
            shop.gameObject.SetActive(false);
        }

        public void SetShop(bool open) => shop.gameObject.SetActive(open);

        void RefreshShop()
        {
            shopCoins.text = "$" + g.Economy.Coins;
            foreach (var row in rows)
            {
                var up = g.Upgrades;
                var def = up.Def(row.Id);
                int lv = up.Level(row.Id), max = up.MaxLevel(row.Id);
                row.Info.text = "Lv " + lv + "/" + max + "\n" + def.Format(up.Value(row.Id)) + (up.IsMaxed(row.Id) ? "" : "  >  " + def.Format(up.NextValue(row.Id)));
                bool locked = up.IsLocked(row.Id);
                row.Locked.text = locked ? up.MissingText(row.Id) : "";
                if (up.IsMaxed(row.Id)) { UIKit.SetButtonText(row.Buy, "MAX"); row.Buy.interactable = false; }
                else
                {
                    int cost = up.NextCost(row.Id);
                    UIKit.SetButtonText(row.Buy, locked ? "LOCKED" : "$" + cost);
                    row.Buy.interactable = !locked && g.Economy.Coins >= cost;
                }
            }
        }

        // ------------------------------------------------------------------ title and win
        void BuildTitle()
        {
            title = UIKit.Layer("Title", root, new Color(0.02f, 0.02f, 0.05f, 0.72f));
            var p = UIKit.Panel("Panel", title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 620), UIKit.PanelSolid);
            UIKit.Label("Name", p, "CLEAN THE FLUE: ROOFTOPS", 44, UIKit.Gold, new Vector2(0, -30), new Vector2(980, 60), TextAnchor.MiddleCenter, true);
            UIKit.Label("Pitch", p,
                "Six chimneys on Coal Row and a long night ahead. Walk the roofs, sweep each flue with your rods, and dig out " +
                "what people dropped down them years ago. Sell soot at the scaffold hopper, buy longer rods, then bolt rotary machines " +
                "onto the stacks and lay a soot line of chutes and downpipes so the bags ride down to the merchant's cart on their own.",
                21, UIKit.Cream, new Vector2(60, -110), new Vector2(860, 190), TextAnchor.UpperCenter);
            UIKit.Label("Controls", p,
                "WASD move   Mouse look   Space jump   Shift run\n" +
                "Hold LMB sweep   Click finds   E use / sell / contracts / machines\n" +
                "Tab upgrades   B build the soot line (1 chute, 2 downpipe, R rotate, RMB remove)   F headlamp",
                19, UIKit.Dim, new Vector2(40, -320), new Vector2(900, 110), TextAnchor.MiddleCenter);
            UIKit.Button("Start", p, "START SWEEPING", new Vector2(330, -470), new Vector2(320, 70), UIKit.ButtonWarm, () => g.StartGame(), 28);
            UIKit.Button("Hub", p, "Back to hub", new Vector2(390, -556), new Vector2(200, 44), UIKit.ButtonCool, ConceptRuntime.BackToHub, 20);
        }

        public void ShowTitle(bool on) => title.gameObject.SetActive(on);

        void BuildWin()
        {
            win = UIKit.Layer("Win", root, new Color(0.02f, 0.02f, 0.05f, 0.6f));
            var p = UIKit.Panel("Panel", win, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560), UIKit.PanelSolid);
            UIKit.Label("Head", p, "COAL ROW IS SWEPT", 42, UIKit.Gold, new Vector2(0, -30), new Vector2(820, 60), TextAnchor.MiddleCenter, true);
            winStats = UIKit.Label("Stats", p, "", 22, UIKit.Cream, new Vector2(60, -110), new Vector2(700, 300), TextAnchor.UpperCenter);
            UIKit.Button("Keep", p, "Keep sweeping", new Vector2(150, -450), new Vector2(240, 62), UIKit.ButtonGreen, () => g.CloseWin(), 24);
            UIKit.Button("Hub", p, "Back to hub", new Vector2(430, -450), new Vector2(240, 62), UIKit.ButtonCool, ConceptRuntime.BackToHub, 24);
            win.gameObject.SetActive(false);
        }

        public void ShowWin(bool on, string stats = "")
        {
            win.gameObject.SetActive(on);
            if (on) winStats.text = stats;
        }

        // ------------------------------------------------------------------ popups
        public void Popup(Vector3 world, string text, Color color)
        {
            if (pops.Count > 24) return;
            var t = UIKit.Label("Pop", hud, text, 26, color, Vector2.zero, new Vector2(200, 34), TextAnchor.MiddleCenter, true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pops.Add(new Pop { Rt = t.rectTransform, T = t, World = world });
        }

        void UpdatePops()
        {
            var cam = g.Player.Cam;
            var scale = root.localScale.x <= 0f ? 1f : root.localScale.x;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.Age += Time.deltaTime;
                var sp = cam.WorldToScreenPoint(p.World + Vector3.up * p.Age * 0.6f);
                bool visible = sp.z > 0f && Vector3.Distance(cam.transform.position, p.World) < 45f;
                p.Rt.gameObject.SetActive(visible);
                p.Rt.anchoredPosition = new Vector2(sp.x, sp.y) / scale;
                var c = p.T.color;
                c.a = Mathf.Clamp01(1.6f - p.Age);
                p.T.color = c;
                if (p.Age > 1.6f)
                {
                    Destroy(p.Rt.gameObject);
                    pops.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------------ refresh
        readonly StringBuilder sb = new StringBuilder();

        void Update()
        {
            if (g == null || g.Economy == null) return;
            var eco = g.Economy;
            var up = g.Upgrades;
            coins.text = "$" + eco.Coins;
            UIKit.SetBar(sackFill, eco.Sack / eco.Capacity);
            sackText.text = "Sack " + Mathf.FloorToInt(eco.Sack) + " / " + Mathf.RoundToInt(eco.Capacity) + "   ($" + eco.SackWorth + ")";
            sackText.color = eco.SackFull ? UIKit.Bad : UIKit.Cream;
            toolText.text = "Rods " + up.Value(RoofUpgrade.Rods).ToString("0.0") + " m   Brush " + Mathf.RoundToInt(up.Value(RoofUpgrade.Brush) * 100) +
                            " cm   Bristles x" + up.Value(RoofUpgrade.Bristles).ToString("0.#") +
                            "\nMachines " + g.MachinesInstalled + "/" + g.MachinesOwned + "   Finds " + g.FindsCollected + "/" + g.FindsTotal;

            sb.Clear();
            foreach (var ch in g.World.Chimneys)
            {
                string name = ch.Address.Length > 22 ? ch.Address.Substring(0, 22) : ch.Address;
                if (!ch.Unlocked) sb.Append("<color=#8a8378>").Append(name).Append("   locked  $").Append(ch.ContractCost).Append("</color>\n");
                else
                {
                    int pct = Mathf.FloorToInt(ch.CleanFraction * 100f);
                    sb.Append(ch.Swept ? "<color=#8fdc75>" : "<color=#f7eed9>").Append(name).Append("   ").Append(pct).Append("%");
                    sb.Append("   finds ").Append(ch.Finds.Count - ch.FindsLeft).Append("/").Append(ch.Finds.Count);
                    if (ch.Machine != null) sb.Append(ch.Machine.Stalled ? "   <color=#ff8060>[M full]</color>" : ch.Machine.Connected ? "   [M>line]" : "   [M]");
                    sb.Append("</color>\n");
                }
            }
            chimneys.text = sb.ToString();

            var tool = g.Tool;
            prompt.text = tool.Prompt;
            prompt.color = tool.Highlight ? UIKit.Gold : UIKit.Cream;
            sub.text = tool.SubPrompt;
            crosshair.color = tool.Highlight ? UIKit.Gold : new Color(1f, 1f, 1f, 0.7f);
            crosshair.rectTransform.sizeDelta = tool.Highlight ? new Vector2(14, 14) : new Vector2(9, 9);

            bool hasGauge = up.Value(RoofUpgrade.Gauge) > 0f;
            gaugeRoot.gameObject.SetActive(hasGauge);
            if (hasGauge) UIKit.SetBar(gaugeFill, tool.GaugeLevel);

            var line = g.Line;
            lineRoot.gameObject.SetActive(line.Unlocked);
            if (line.Unlocked)
                lineText.text = line.BagsShipped + " bags shipped   <color=#ffd27a>$" + line.Earned + "</color>   " +
                                (line.BagsLost > 0 ? "<color=#ff8060>" + line.BagsLost + " lost</color>" : "0 lost") +
                                "\n" + line.InTransit + " on the roof" + (line.Jammed > 0 ? "   <color=#ff8060>" + line.Jammed + " jammed</color>" : "") +
                                "   " + line.Chutes + " chutes, " + line.Pipes + " pipes";

            buildRoot.gameObject.SetActive(tool.BuildMode);
            if (tool.BuildMode)
            {
                string a = tool.Selected == PieceKind.Chute ? "<color=#ffd27a>[1] CHUTE $" + SootLine.ChuteCost + "</color>" : "[1] Chute $" + SootLine.ChuteCost;
                string b = tool.Selected == PieceKind.Downpipe ? "<color=#ffd27a>[2] DOWNPIPE $" + SootLine.PipeCost + "</color>" : "[2] Downpipe $" + SootLine.PipeCost;
                string dir = tool.Dir == Flow.Down ? "down-slope" : tool.Dir == Flow.Right ? "right" : "left";
                buildBar.text = "BUILD   " + a + "    " + b + "    R: " + dir + "    RMB remove    B exit";
            }

            controls.text = tool.BuildMode
                ? "Blue plates: machine spouts   Green plates: gutter over a cart   Bags slide down and sideways, never uphill"
                : "WASD move   Space jump   LMB sweep   E use   Tab upgrades   B build line   F headlamp   Esc pause";

            if (ShopOpen) RefreshShop();
            UpdatePops();
        }
    }
}
