using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ConceptGames.Hub
{
    /// <summary>
    /// The main menu: a launcher for every concept game in <see cref="ConceptCatalog"/>.
    /// Pick a card on the left, read about it on the right, press Play.
    /// </summary>
    public class HubMenu : MonoBehaviour
    {
        ConceptInfo selected;
        Text detailTitle, detailStatus, detailBody, detailControls;
        Image detailAccent;
        readonly List<(ConceptInfo info, Image bg)> cards = new List<(ConceptInfo, Image)>();
        RawImage background;
        Texture2D gradient;

        void Awake()
        {
            ConceptServices.Ensure();
            Time.timeScale = 1f;

            var camGo = new GameObject("HubCamera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
            camGo.AddComponent<AudioListener>();

            var canvas = UIKit.Canvas("HubCanvas", transform, 0);
            BuildBackground(canvas.transform);
            BuildLayout(canvas.transform);
            if (ConceptCatalog.Games.Count > 0) Select(ConceptCatalog.Games[0]);
        }

        void BuildBackground(Transform canvas)
        {
            gradient = new Texture2D(1, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 256; y++)
            {
                float t = y / 255f;
                var c = Color.Lerp(new Color(0.16f, 0.09f, 0.07f), new Color(0.05f, 0.06f, 0.11f), Mathf.SmoothStep(0, 1, t));
                gradient.SetPixel(0, y, c);
            }
            gradient.Apply();
            var bg = new GameObject("Background", typeof(RectTransform), typeof(RawImage));
            UIKit.Stretch(bg.GetComponent<RectTransform>(), canvas);
            background = bg.GetComponent<RawImage>();
            background.texture = gradient;
            background.raycastTarget = false;
        }

        void BuildLayout(Transform canvas)
        {
            var root = UIKit.Layer("Hub", canvas);
            UIKit.Label("Title", root, "CONCEPT GAMES", 76, UIKit.Gold, new Vector2(90, -70), new Vector2(1000, 90), TextAnchor.MiddleLeft, true);
            UIKit.Label("Subtitle", root, "Small prototypes to test game ideas. Pick one and play.", 26, UIKit.Dim,
                new Vector2(94, -156), new Vector2(1000, 36));

            // list of games
            UIKit.Label("ListTitle", root, "GAMES", 20, UIKit.Dim, new Vector2(94, -226), new Vector2(400, 28), TextAnchor.MiddleLeft, true);
            float y = -262;
            foreach (var g in ConceptCatalog.Games)
            {
                var info = g;
                var card = UIKit.Box("Card_" + g.Id, root, new Vector2(90, y), new Vector2(640, 118), UIKit.Card);
                var bg = card.GetComponent<Image>();
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => Select(info));
                UIKit.Box("Accent", card, new Vector2(0, 0), new Vector2(10, 118), g.Accent).GetComponent<Image>().raycastTarget = false;
                UIKit.Label("Name", card, g.Title, 32, UIKit.Cream, new Vector2(30, -14), new Vector2(440, 42), TextAnchor.MiddleLeft, true);
                UIKit.Label("Pitch", card, g.Pitch, 19, UIKit.Dim, new Vector2(30, -58), new Vector2(580, 52), TextAnchor.UpperLeft);
                var chip = UIKit.Box("Status", card, new Vector2(490, -16), new Vector2(130, 34), new Color(g.Accent.r, g.Accent.g, g.Accent.b, 0.25f));
                chip.GetComponent<Image>().raycastTarget = false;
                UIKit.Label("StatusText", chip, g.Status, 18, g.Accent, Vector2.zero, new Vector2(130, 34), TextAnchor.MiddleCenter, true);
                cards.Add((info, bg));
                y -= 132;
            }
            var add = UIKit.Box("AddCard", root, new Vector2(90, y), new Vector2(640, 84), new Color(1f, 1f, 1f, 0.04f));
            add.GetComponent<Image>().raycastTarget = false;
            UIKit.Label("AddText", add, "+ New concept: add an entry to ConceptCatalog.cs (see the README)", 18, UIKit.Dim,
                new Vector2(30, 0), new Vector2(600, 84), TextAnchor.MiddleLeft);

            // detail panel
            var detail = UIKit.Panel("Detail", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-90, -226),
                new Vector2(920, 640), UIKit.PanelBg);
            detailAccent = UIKit.Box("Accent", detail, new Vector2(0, 0), new Vector2(920, 10), UIKit.Gold).GetComponent<Image>();
            detailTitle = UIKit.Label("DTitle", detail, "", 52, UIKit.Cream, new Vector2(44, -36), new Vector2(700, 70), TextAnchor.MiddleLeft, true);
            detailStatus = UIKit.Label("DStatus", detail, "", 22, UIKit.Gold, new Vector2(44, -104), new Vector2(700, 30), TextAnchor.MiddleLeft, true);
            detailBody = UIKit.Label("DBody", detail, "", 23, UIKit.Cream, new Vector2(44, -152), new Vector2(830, 260), TextAnchor.UpperLeft);
            UIKit.Label("DControlsTitle", detail, "CONTROLS", 18, UIKit.Dim, new Vector2(44, -420), new Vector2(400, 26), TextAnchor.MiddleLeft, true);
            detailControls = UIKit.Label("DControls", detail, "", 20, UIKit.Dim, new Vector2(44, -450), new Vector2(830, 60), TextAnchor.UpperLeft);
            UIKit.Button("Play", detail, "PLAY", new Vector2(44, -544), new Vector2(300, 74), UIKit.ButtonWarm,
                () => { if (selected != null) ConceptRuntime.LoadGame(selected); }, 34);

            // footer
            UIKit.Button("Settings", root, "Settings", new Vector2(90, -980), new Vector2(220, 58), UIKit.ButtonCool,
                () => ConceptServices.Settings.Open(null), 24);
            UIKit.Button("Quit", root, "Quit", new Vector2(326, -980), new Vector2(160, 58), new Color(0.45f, 0.2f, 0.18f),
                ConceptRuntime.Quit, 24);
            UIKit.Label("Footer", root, "Esc: pause in any game     F3: debug panel     Enter: play selected", 18, UIKit.Dim,
                new Vector2(520, -980), new Vector2(900, 58), TextAnchor.MiddleLeft);
        }

        void Select(ConceptInfo info)
        {
            selected = info;
            detailTitle.text = info.Title;
            detailStatus.text = info.Status.ToUpperInvariant();
            detailStatus.color = info.Accent;
            detailAccent.color = info.Accent;
            detailBody.text = info.Description;
            detailControls.text = info.Controls;
            foreach (var c in cards) c.bg.color = c.info == info ? new Color(0.26f, 0.19f, 0.15f, 0.98f) : UIKit.Card;
        }

        void Update()
        {
            if (selected != null && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                && !ConceptServices.Settings.IsOpen)
                ConceptRuntime.LoadGame(selected);
        }

        void OnDestroy()
        {
            if (gradient != null) Destroy(gradient);
        }
    }
}
