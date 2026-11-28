using System.Collections.Generic;
using ConceptGames;
using UnityEngine;
using UnityEngine.UI;

namespace CleanTheFlue
{
    /// <summary>
    /// Full-screen talent tree (Tab). Three branches - Brushwork, Business, Machinery - with one row of
    /// level nodes per upgrade. Some nodes are gated behind levels in other branches.
    /// </summary>
    public class TalentScreen : MonoBehaviour
    {
        GameBootstrap game;
        RectTransform layer;
        Text coinsText, detailName, detailBody, detailCost, detailReq;
        Button buyButton;
        UpgradeId selectedId = UpgradeId.Brush;
        public bool IsOpen => layer != null && layer.gameObject.activeSelf;

        class Node
        {
            public UpgradeId Id;
            public int Level; // 1-based
            public Image Bg, Ring;
            public Text Roman, Cost;
        }
        readonly List<Node> nodes = new List<Node>();
        readonly List<(UpgradeId id, int level, Image line)> links = new List<(UpgradeId, int, Image)>();

        static readonly string[] Roman = { "I", "II", "III", "IV", "V" };

        public void Init(GameBootstrap game, Transform canvas)
        {
            this.game = game;
            layer = UIKit.Layer("Talents", canvas, new Color(0.03f, 0.03f, 0.05f, 0.9f));
            UIKit.Label("Title", layer, "SWEEP'S TALENTS", 56, UIKit.Gold, new Vector2(110, -50), new Vector2(900, 70), TextAnchor.MiddleLeft, true);
            UIKit.Label("Sub", layer, "Click a node to inspect it. Tab or Esc to close.", 22, UIKit.Dim, new Vector2(114, -118), new Vector2(900, 30));
            coinsText = UIKit.Label("Coins", layer, "", 40, UIKit.Gold, new Vector2(1310, -54), new Vector2(500, 60), TextAnchor.MiddleRight, true);

            Branch("Brushwork", "How fast your own hands clear soot", new Vector2(110, -180), new[] { UpgradeId.Brush, UpgradeId.Bristles }, new Color(1f, 0.65f, 0.3f));
            Branch("Business", "How much a sack of soot earns", new Vector2(680, -180), new[] { UpgradeId.Sack, UpgradeId.Merchant }, new Color(0.56f, 0.86f, 0.46f));
            Branch("Machinery", "Sweeping without lifting a finger", new Vector2(1250, -180), new[] { UpgradeId.Rotary }, new Color(0.55f, 0.75f, 1f));

            // detail / buy panel
            var d = UIKit.Box("Detail", layer, new Vector2(110, -700), new Vector2(1700, 250), UIKit.PanelBg);
            detailName = UIKit.Label("DName", d, "", 36, UIKit.Cream, new Vector2(40, -24), new Vector2(1000, 50), TextAnchor.MiddleLeft, true);
            detailBody = UIKit.Label("DBody", d, "", 24, UIKit.Dim, new Vector2(40, -84), new Vector2(1100, 70), TextAnchor.UpperLeft);
            detailReq = UIKit.Label("DReq", d, "", 22, UIKit.Bad, new Vector2(40, -170), new Vector2(1100, 40), TextAnchor.MiddleLeft, true);
            detailCost = UIKit.Label("DCost", d, "", 44, UIKit.Gold, new Vector2(1200, -40), new Vector2(460, 60), TextAnchor.MiddleRight, true);
            buyButton = UIKit.Button("Buy", d, "BUY", new Vector2(1360, -130), new Vector2(300, 78), UIKit.ButtonWarm,
                () => game.BuyUpgrade(selectedId), 32);
            UIKit.Button("Close", layer, "Close  [Tab]", new Vector2(1610, -980), new Vector2(200, 56), UIKit.ButtonCool, Close, 22);

            layer.gameObject.SetActive(false);
        }

        void Branch(string title, string blurb, Vector2 pos, UpgradeId[] ids, Color accent)
        {
            var p = UIKit.Box(title, layer, pos, new Vector2(540, 490), new Color(0.08f, 0.07f, 0.09f, 0.95f));
            UIKit.Box("Accent", p, Vector2.zero, new Vector2(540, 8), accent);
            UIKit.Label("BTitle", p, title.ToUpperInvariant(), 30, accent, new Vector2(30, -24), new Vector2(480, 40), TextAnchor.MiddleLeft, true);
            UIKit.Label("BBlurb", p, blurb, 19, UIKit.Dim, new Vector2(30, -66), new Vector2(480, 28));
            float y = -120;
            foreach (var id in ids)
            {
                var def = game.Upgrades.Def(id);
                UIKit.Label("UName", p, def.Name, 24, UIKit.Cream, new Vector2(30, y), new Vector2(480, 32), TextAnchor.MiddleLeft, true);
                int levels = def.Costs.Length;
                for (int lv = 1; lv <= levels; lv++)
                {
                    float x = 30 + (lv - 1) * 170;
                    if (lv > 1)
                    {
                        var line = UIKit.Box("Link", p, new Vector2(x - 74, y - 92), new Vector2(74, 8), UIKit.CardOff);
                        line.GetComponent<Image>().raycastTarget = false;
                        links.Add((id, lv, line.GetComponent<Image>()));
                    }
                    nodes.Add(MakeNode(p, id, lv, new Vector2(x, y - 46)));
                }
                y -= 186;
            }
        }

        Node MakeNode(Transform parent, UpgradeId id, int level, Vector2 pos)
        {
            var n = new Node { Id = id, Level = level };
            var ring = UIKit.Box("Node", parent, pos, new Vector2(96, 96), UIKit.Dim);
            n.Ring = ring.GetComponent<Image>();
            var inner = UIKit.Box("Inner", ring, new Vector2(5, -5), new Vector2(86, 86), UIKit.Card);
            n.Bg = inner.GetComponent<Image>();
            n.Bg.raycastTarget = false;
            n.Roman = UIKit.Label("Roman", inner, Roman[level - 1], 30, UIKit.Cream, new Vector2(0, -6), new Vector2(86, 44), TextAnchor.MiddleCenter, true);
            n.Cost = UIKit.Label("Cost", inner, "", 17, UIKit.Dim, new Vector2(0, -50), new Vector2(86, 28), TextAnchor.MiddleCenter, true);
            var btn = ring.gameObject.AddComponent<Button>();
            btn.targetGraphic = n.Ring;
            btn.onClick.AddListener(() => { selectedId = id; game.Audio.Play("click", 0.5f); });
            return n;
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
            game.Audio.Play("click", 0.6f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            layer.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            var up = game.Upgrades;
            var eco = game.Economy;
            coinsText.text = "$" + eco.Coins.ToString("N0");

            foreach (var n in nodes)
            {
                int have = up.Level(n.Id);
                bool owned = have >= n.Level;
                bool next = have == n.Level - 1;
                bool gated = !up.RequirementsMet(n.Id, n.Level);
                int cost = up.Def(n.Id).Costs[n.Level - 1];
                bool afford = eco.Coins >= cost;
                bool selected = n.Id == selectedId && (next || (owned && up.IsMaxed(n.Id) && n.Level == up.MaxLevel(n.Id)));

                if (owned) { n.Bg.color = new Color(0.55f, 0.4f, 0.16f); n.Ring.color = UIKit.Gold; n.Cost.text = "owned"; n.Cost.color = UIKit.Cream; }
                else if (next && !gated)
                {
                    n.Bg.color = UIKit.Card;
                    float pulse = afford ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f) : 0.6f;
                    n.Ring.color = afford ? new Color(1f, 0.9f, 0.7f) * pulse : UIKit.Dim * 0.8f;
                    n.Cost.text = "$" + cost; n.Cost.color = afford ? UIKit.Gold : UIKit.Bad;
                }
                else
                {
                    n.Bg.color = UIKit.CardOff;
                    n.Ring.color = new Color(0.3f, 0.29f, 0.28f);
                    n.Cost.text = gated && next ? "locked" : "$" + cost;
                    n.Cost.color = new Color(0.5f, 0.48f, 0.45f);
                }
                n.Roman.color = owned ? UIKit.Cream : next && !gated ? UIKit.Cream : new Color(0.55f, 0.52f, 0.5f);
                if (selected) n.Ring.color = Color.Lerp(n.Ring.color, Color.white, 0.5f);
            }
            foreach (var l in links)
                l.line.color = up.Level(l.id) >= l.level ? UIKit.Gold : up.Level(l.id) == l.level - 1 ? UIKit.Dim : UIKit.CardOff;

            // detail panel
            var def = up.Def(selectedId);
            bool maxed = up.IsMaxed(selectedId);
            int nextLv = up.Level(selectedId) + 1;
            detailName.text = def.Name + "   Lv " + up.Level(selectedId) + " / " + up.MaxLevel(selectedId);
            detailBody.text = def.Blurb + ".\n" + (maxed
                ? "Maxed out: " + def.Format(up.Value(selectedId))
                : "Now " + def.Format(up.Value(selectedId)) + "   >   next " + def.Format(up.NextValue(selectedId)));
            detailReq.text = maxed ? "" : up.MissingText(selectedId, nextLv);
            detailCost.text = maxed ? "MAX" : "$" + up.NextCost(selectedId);
            detailCost.color = maxed ? UIKit.Dim : eco.Coins >= up.NextCost(selectedId) ? UIKit.Gold : UIKit.Bad;
            buyButton.interactable = !maxed && !up.IsLocked(selectedId) && eco.Coins >= up.NextCost(selectedId);
        }
    }
}
