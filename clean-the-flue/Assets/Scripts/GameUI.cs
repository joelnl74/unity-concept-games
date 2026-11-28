using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanTheFlue
{
    /// <summary>All screens and the HUD, built with uGUI in code (no prefabs to break).</summary>
    public class GameUI : MonoBehaviour
    {
        static readonly Color PanelCol = new Color(0.07f, 0.06f, 0.08f, 0.86f);
        static readonly Color CardCol = new Color(0.16f, 0.13f, 0.12f, 0.95f);
        static readonly Color CardOff = new Color(0.11f, 0.1f, 0.1f, 0.9f);
        static readonly Color Gold = new Color(1f, 0.79f, 0.36f);
        static readonly Color Cream = new Color(0.97f, 0.93f, 0.85f);
        static readonly Color Dim = new Color(0.68f, 0.64f, 0.58f);
        static readonly Color Good = new Color(0.56f, 0.86f, 0.46f);
        static readonly Color Bad = new Color(1f, 0.5f, 0.38f);

        GameBootstrap game;
        RectTransform canvasRect;
        GameObject hud, titleScreen, winScreen, help;
        Text coinsText, sackText, sellText, progressText, gaugeLabel, toastText, obj1, obj2, winStats;
        RectTransform sackFill, progressFill, gaugeFill;
        Image sackFillImg, gaugeFillImg;
        Button sellButton;
        float coinPunch, toastTimer;
        int shownCoins;

        class Card
        {
            public UpgradeId Id;
            public Button Button;
            public Image Bg;
            public Text Name, Info, Cost, Level;
        }
        readonly List<Card> cards = new List<Card>();

        class Floater { public Text Text; public Vector3 World; public float Age; public float Life; }
        readonly List<Floater> floaters = new List<Floater>();

        // ------------------------------------------------------------------ build
        public void Init(GameBootstrap game)
        {
            this.game = game;

            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasRect = canvasGo.GetComponent<RectTransform>();

            if (EventSystem.current == null)
            {
                // kept outside the game root so it survives a restart
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            BuildHud(canvasRect);
            BuildTitle(canvasRect);
            BuildWin(canvasRect);
            ShowTitle(true);
        }

        void BuildHud(RectTransform root)
        {
            hud = new GameObject("HUD", typeof(RectTransform)).gameObject;
            var h = Stretch(hud.GetComponent<RectTransform>(), root);

            // --- money + sack (top left)
            var left = Panel("Wallet", h, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 236), PanelCol);
            var coin = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
            coin.transform.SetParent(left, false);
            Place(coin.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -20), new Vector2(54, 54));
            coin.GetComponent<Image>().sprite = GameAssets.SpriteOf("coin");
            coinsText = Label("Coins", left, "0", 50, Gold, new Vector2(88, -14), new Vector2(320, 64), TextAnchor.MiddleLeft, true);
            Label("SackLabel", left, "Soot sack", 22, Dim, new Vector2(22, -86), new Vector2(200, 30), TextAnchor.MiddleLeft, false);
            sackText = Label("SackAmount", left, "0 / 40", 22, Cream, new Vector2(210, -86), new Vector2(198, 30), TextAnchor.MiddleRight, false);
            var bar = Bar("SackBar", left, new Vector2(22, -120), new Vector2(386, 22), new Color(0.55f, 0.45f, 0.3f), out sackFill);
            sackFillImg = sackFill.GetComponent<Image>();
            sellButton = MakeButton("Sell", left, new Vector2(22, -158), new Vector2(386, 58), new Color(0.32f, 0.5f, 0.24f), out sellText);
            sellButton.onClick.AddListener(() => game.SellSoot());

            // --- the job (objectives)
            var job = Panel("Job", h, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -274), new Vector2(430, 132), PanelCol);
            Label("JobTitle", job, "Job: No. 14 Ashby Row", 24, Gold, new Vector2(22, -12), new Vector2(390, 34), TextAnchor.MiddleLeft, true);
            obj1 = Label("Obj1", job, "", 21, Cream, new Vector2(22, -50), new Vector2(390, 30), TextAnchor.MiddleLeft, false);
            obj2 = Label("Obj2", job, "", 21, Cream, new Vector2(22, -84), new Vector2(390, 30), TextAnchor.MiddleLeft, false);

            // --- clean progress (top centre)
            var prog = Panel("Progress", h, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(620, 76), PanelCol);
            progressText = Label("ProgressText", prog, "Flue 0% clean", 24, Cream, new Vector2(20, -8), new Vector2(580, 30), TextAnchor.MiddleCenter, true);
            Bar("ProgressBar", prog, new Vector2(20, -44), new Vector2(580, 18), new Color(0.85f, 0.55f, 0.25f), out progressFill);

            // --- toast
            toastText = Label("Toast", h, "", 30, Cream, Vector2.zero, new Vector2(1100, 50), TextAnchor.MiddleCenter, true);
            Place(toastText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -116), new Vector2(1100, 50));

            // --- shop (right)
            var shop = Panel("Shop", h, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(460, 66 + 5 * 102), PanelCol);
            Label("ShopTitle", shop, "Sweep's shop", 28, Gold, new Vector2(22, -12), new Vector2(300, 40), TextAnchor.MiddleLeft, true);
            Label("ShopKeys", shop, "keys 1-5", 18, Dim, new Vector2(300, -14), new Vector2(140, 36), TextAnchor.MiddleRight, false);
            for (int i = 0; i < 5; i++) cards.Add(MakeCard(shop, (UpgradeId)i, new Vector2(16, -62 - i * 102)));

            // --- draught gauge (bottom centre)
            var gauge = Panel("Gauge", h, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(560, 78), PanelCol);
            gaugeLabel = Label("GaugeLabel", gauge, "Draught gauge", 21, Dim, new Vector2(20, -8), new Vector2(520, 28), TextAnchor.MiddleCenter, false);
            Bar("GaugeBar", gauge, new Vector2(20, -44), new Vector2(520, 18), Good, out gaugeFill);
            gaugeFillImg = gaugeFill.GetComponent<Image>();

            // --- controls hint
            var hint = Label("Hint", h, "Hold LMB: brush    Click sack / E: sell    Scroll: zoom    W/S or right-drag: move    M: music    F1: help",
                18, Dim, Vector2.zero, new Vector2(1200, 28), TextAnchor.MiddleLeft, false);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 112), new Vector2(1200, 28));
            hint.rectTransform.anchoredPosition = new Vector2(24, 8);

            // --- help overlay (F1)
            help = Panel("Help", h, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 46), new Vector2(560, 250), PanelCol).gameObject;
            Label("HelpText", help.transform, "How to sweep\n" +
                "- Hold the left mouse button on the soot to scrub it loose.\n" +
                "- Soot falls into the hearth and fills your sack. A full sack spills.\n" +
                "- Click the sack (or press E) to sell. Spend coins in the shop.\n" +
                "- Deeper soot is caked and tar is toughest: get stiffer bristles.\n" +
                "- The draught gauge ticks faster near something stuck in the flue.\n" +
                "- R restarts. F9 gives 500 coins (playtest cheat).",
                19, Cream, new Vector2(20, -14), new Vector2(520, 226), TextAnchor.UpperLeft, false);
            help.SetActive(false);
        }

        Card MakeCard(RectTransform parent, UpgradeId id, Vector2 pos)
        {
            var c = new Card { Id = id };
            var go = new GameObject("Card_" + id, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(428, 92));
            c.Bg = go.GetComponent<Image>();
            c.Bg.sprite = GameAssets.SpriteOf("ui_round", 20);
            c.Bg.type = Image.Type.Sliced;
            c.Bg.color = CardCol;
            c.Button = go.GetComponent<Button>();
            c.Button.targetGraphic = c.Bg;
            var colors = c.Button.colors;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.8f);
            c.Button.colors = colors;
            c.Button.onClick.AddListener(() => game.BuyUpgrade(id));
            c.Name = Label("Name", rt, (int)id + 1 + "  " + game.Upgrades.Def(id).Name, 22, Cream, new Vector2(16, -10), new Vector2(300, 30), TextAnchor.MiddleLeft, true);
            c.Info = Label("Info", rt, "", 18, Dim, new Vector2(16, -46), new Vector2(300, 40), TextAnchor.UpperLeft, false);
            c.Cost = Label("Cost", rt, "", 26, Gold, new Vector2(300, -10), new Vector2(112, 34), TextAnchor.MiddleRight, true);
            c.Level = Label("Level", rt, "", 17, Dim, new Vector2(300, -50), new Vector2(112, 28), TextAnchor.MiddleRight, false);
            return c;
        }

        void BuildTitle(RectTransform root)
        {
            titleScreen = new GameObject("Title", typeof(RectTransform), typeof(Image));
            var t = Stretch(titleScreen.GetComponent<RectTransform>(), root);
            titleScreen.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.45f);
            var p = Panel("TitlePanel", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(820, 560), PanelCol);
            Label("Title", p, "CLEAN THE FLUE", 72, Gold, new Vector2(0, -40), new Vector2(820, 90), TextAnchor.MiddleCenter, true);
            Label("Sub", p, "a chimney sweep incremental  -  playtest build", 26, Dim, new Vector2(0, -126), new Vector2(820, 36), TextAnchor.MiddleCenter, false);
            Label("Body", p,
                "The flue at No. 14 Ashby Row is choked solid, the fire smokes into the parlour,\n" +
                "and Grandma swears her ring fell down it in 1871.\n\n" +
                "Scrub the soot loose. Sell it by the sack. Buy better brushes.\n" +
                "Sweep the flue clean and find what's stuck inside.",
                24, Cream, new Vector2(50, -190), new Vector2(720, 220), TextAnchor.UpperCenter, false);
            var start = MakeButton("Start", p, new Vector2(260, -430), new Vector2(300, 74), new Color(0.75f, 0.45f, 0.18f), out var startText);
            startText.text = "Start sweeping";
            startText.fontSize = 30;
            start.onClick.AddListener(() => game.StartGame());
            Label("Foot", p, "Hold left mouse to brush  -  all art and audio generated for this prototype", 17, Dim,
                new Vector2(0, -516), new Vector2(820, 30), TextAnchor.MiddleCenter, false);
        }

        void BuildWin(RectTransform root)
        {
            winScreen = new GameObject("Win", typeof(RectTransform), typeof(Image));
            var w = Stretch(winScreen.GetComponent<RectTransform>(), root);
            winScreen.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.5f);
            var p = Panel("WinPanel", w, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 560), PanelCol);
            Label("WinTitle", p, "FLUE SWEPT!", 66, Gold, new Vector2(0, -36), new Vector2(760, 84), TextAnchor.MiddleCenter, true);
            winStats = Label("WinStats", p, "", 24, Cream, new Vector2(60, -136), new Vector2(640, 280), TextAnchor.UpperLeft, false);
            var again = MakeButton("Again", p, new Vector2(70, -446), new Vector2(300, 70), new Color(0.75f, 0.45f, 0.18f), out var againText);
            againText.text = "Sweep again";
            again.onClick.AddListener(() => game.Restart());
            var keep = MakeButton("Keep", p, new Vector2(390, -446), new Vector2(300, 70), new Color(0.25f, 0.27f, 0.32f), out var keepText);
            keepText.text = "Keep looking around";
            keep.onClick.AddListener(() => ShowWin(false, null));
            winScreen.SetActive(false);
        }

        // ------------------------------------------------------------------ public api
        public void ShowTitle(bool on)
        {
            titleScreen.SetActive(on);
            hud.SetActive(!on);
        }

        public void ShowWin(bool on, string stats)
        {
            if (stats != null) winStats.text = stats;
            winScreen.SetActive(on);
        }

        public void ToggleHelp() { help.SetActive(!help.activeSelf); }

        public void Toast(string message, Color color, float seconds = 2.6f)
        {
            toastText.text = message;
            toastText.color = color;
            toastTimer = seconds;
        }
        public void Toast(string message) { Toast(message, Cream); }
        public static Color GoodColour => Good;
        public static Color BadColour => Bad;
        public static Color GoldColour => Gold;

        public void PunchCoins() { coinPunch = 1f; }

        /// <summary>Text that rises from a world position and fades out.</summary>
        public void Float(Vector3 world, string text, Color color, int size = 34)
        {
            var t = Label("Floater", canvasRect, text, size, color, Vector2.zero, new Vector2(300, 60), TextAnchor.MiddleCenter, true);
            t.raycastTarget = false;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            floaters.Add(new Floater { Text = t, World = world, Life = 1.3f });
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (game == null) return;
            var eco = game.Economy;
            var up = game.Upgrades;

            // coins count up smoothly
            if (shownCoins != eco.Coins)
            {
                int diff = eco.Coins - shownCoins;
                int step = Mathf.Max(1, Mathf.Abs(diff) / 8);
                shownCoins += Mathf.Clamp(diff, -step, step);
            }
            coinsText.text = shownCoins.ToString("N0");
            coinPunch = Mathf.MoveTowards(coinPunch, 0, Time.deltaTime * 4f);
            coinsText.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(coinPunch * Mathf.PI) * 0.18f);

            float fill = eco.Capacity > 0 ? eco.SackAmount / eco.Capacity : 0f;
            SetBar(sackFill, fill);
            sackFillImg.color = eco.SackFull ? Color.Lerp(Bad, Gold, Mathf.PingPong(Time.time * 3f, 1f)) : new Color(0.62f, 0.5f, 0.32f);
            sackText.text = Mathf.FloorToInt(eco.SackAmount) + " / " + Mathf.RoundToInt(eco.Capacity) + (eco.SackFull ? "  FULL" : "");
            sackText.color = eco.SackFull ? Bad : Cream;
            sellButton.interactable = eco.SackWorth > 0;
            sellText.text = eco.SackWorth > 0 ? "Sell soot   +$" + eco.SackWorth + "   [E]" : "Sack is empty";

            float clean = game.Column.CleanFraction;
            SetBar(progressFill, clean);
            progressText.text = "Flue " + Mathf.FloorToInt(clean * 100f) + "% clean";

            bool sweptGoal = clean >= GameBootstrap.CleanGoal;
            obj1.text = (sweptGoal ? "[x] " : "[  ] ") + "Sweep the flue to " + Mathf.RoundToInt(GameBootstrap.CleanGoal * 100) + "%";
            obj1.color = sweptGoal ? Good : Cream;
            bool ringDone = game.Ring != null && game.Ring.Collected;
            obj2.text = (ringDone ? "[x] " : "[  ] ") + (ringDone ? "Grandma's ring recovered" : game.Ring != null && game.Ring.Revealed ? "Something glints! Click it" : "Find what's stuck in the flue");
            obj2.color = ringDone ? Good : (game.Ring != null && game.Ring.Revealed ? Gold : Cream);

            foreach (var c in cards)
            {
                var def = up.Def(c.Id);
                bool maxed = up.IsMaxed(c.Id);
                int cost = up.NextCost(c.Id);
                bool affordable = !maxed && eco.Coins >= cost;
                c.Button.interactable = affordable;
                c.Bg.color = maxed ? CardOff : CardCol;
                c.Cost.text = maxed ? "MAX" : "$" + cost;
                c.Cost.color = maxed ? Dim : affordable ? Gold : Bad;
                c.Level.text = "Lv " + up.Level(c.Id) + "/" + up.MaxLevel(c.Id);
                c.Info.text = def.Blurb + "\n" + (maxed ? def.Format(up.Value(c.Id)) : def.Format(up.Value(c.Id)) + "  >  " + def.Format(up.NextValue(c.Id)));
            }

            float g = game.Brush != null ? game.Brush.GaugeReading : 0f;
            SetBar(gaugeFill, g);
            gaugeFillImg.color = Color.Lerp(new Color(0.4f, 0.6f, 0.4f), new Color(1f, 0.6f, 0.2f), g);
            if (ringDone) gaugeLabel.text = "Draught gauge  -  flue is clear of obstructions";
            else gaugeLabel.text = g > 0.6f ? "Draught gauge  -  it's right here!" : g > 0.25f ? "Draught gauge  -  something's blocking nearby" : "Draught gauge  -  move the brush to search";

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                var col = toastText.color;
                col.a = Mathf.Clamp01(toastTimer * 2f);
                toastText.color = col;
            }

            UpdateFloaters();
        }

        void UpdateFloaters()
        {
            var cam = game.Rig.Cam;
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                f.Age += Time.deltaTime;
                if (f.Age >= f.Life || cam == null)
                {
                    Destroy(f.Text.gameObject);
                    floaters.RemoveAt(i);
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(f.World);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local);
                f.Text.rectTransform.anchorMin = f.Text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                f.Text.rectTransform.anchoredPosition = local + new Vector2(0, f.Age * 90f);
                var c = f.Text.color;
                c.a = 1f - Mathf.Clamp01((f.Age - f.Life * 0.5f) / (f.Life * 0.5f));
                f.Text.color = c;
            }
        }

        // ------------------------------------------------------------------ widget helpers
        static RectTransform Stretch(RectTransform rt, Transform parent)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, anchor, pivot, pos, size);
            var img = go.GetComponent<Image>();
            img.sprite = GameAssets.SpriteOf("ui_round", 20);
            img.type = Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        /// <summary>Label positioned from its parent's top-left corner.</summary>
        static Text Label(string name, Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box,
            TextAnchor align, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, box);
            var t = go.GetComponent<Text>();
            t.font = GameAssets.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, Color color, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var img = go.GetComponent<Image>();
            img.sprite = GameAssets.SpriteOf("ui_round", 20);
            img.type = Image.Type.Sliced;
            img.color = color;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            label = Label("Label", rt, name, 24, Cream, Vector2.zero, size, TextAnchor.MiddleCenter, true);
            return b;
        }

        static RectTransform Bar(string name, Transform parent, Vector2 pos, Vector2 size, Color fillColor, out RectTransform fill)
        {
            var bg = Panel(name, parent, new Vector2(0, 1), new Vector2(0, 1), pos, size, new Color(0, 0, 0, 0.55f));
            bg.GetComponent<Image>().pixelsPerUnitMultiplier = 3f; // small rounded corners on thin bars
            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(bg, false);
            fill = f.GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = new Vector2(2, 2);
            fill.offsetMax = new Vector2(-2, -2);
            var img = f.GetComponent<Image>();
            img.sprite = GameAssets.SpriteOf("ui_round", 20);
            img.type = Image.Type.Sliced;
            img.color = fillColor;
            img.pixelsPerUnitMultiplier = 3f;
            return bg;
        }

        static void SetBar(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }
    }
}
