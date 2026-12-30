using ConceptGames;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OrangutanSandbox
{
    /// <summary>
    /// The document's compact HUD: an optional objective top left, a small round map bottom left, and one
    /// contextual prompt pinned to the hold or thing Space or E would use.
    /// </summary>
    public class SandboxHud : MonoBehaviour
    {
        const float MapWorld = 300f, MapView = 62f;     // metres covered by the map picture and by the round window

        SandboxGame game;
        RectTransform canvas, prompt, diamond, speech, line;
        Text promptText, objTitle, objText, speechText, banner, bannerSub, hint;
        CanvasGroup bannerGroup, hintGroup, speechGroup;
        RawImage map;
        RectTransform apeArrow, cartDot, goalDot;
        Texture2D mapTexture;
        Camera mapCam;
        Texture2D disc, arrow;
        Townsperson speaker;
        float speechUntil, bannerAt = -10f, hintUntil;

        public void Init(SandboxGame g)
        {
            game = g;
            var c = UIKit.Canvas("SandboxHud", transform, 5);
            canvas = c.GetComponent<RectTransform>();

            // objective
            var chip = UIKit.Box("Objective", canvas, new Vector2(32, -28), new Vector2(330, 74), new Color(0.07f, 0.06f, 0.05f, 0.55f));
            var icon = MakeImage("Icon", chip, UIKit.Gold, new Vector2(20, 20));
            icon.anchorMin = icon.anchorMax = new Vector2(0, 1);
            icon.anchoredPosition = new Vector2(32, -26);
            icon.localRotation = Quaternion.Euler(0, 0, 45);
            var hole = MakeImage("Hole", icon, new Color(0.14f, 0.11f, 0.08f), new Vector2(11, 11));
            hole.anchoredPosition = Vector2.zero;
            objTitle = UIKit.Label("Title", chip, "", 24, Color.white, new Vector2(58, -8), new Vector2(262, 34), TextAnchor.MiddleLeft, true);
            objText = UIKit.Label("Text", chip, "", 18, UIKit.Cream, new Vector2(58, -38), new Vector2(262, 28));

            // contextual prompt
            line = MakeImage("Line", canvas, new Color(1f, 1f, 1f, 0.85f), new Vector2(2.5f, 30));
            line.pivot = new Vector2(0.5f, 0f);
            diamond = MakeImage("Diamond", canvas, Color.white, new Vector2(17, 17));
            prompt = UIKit.Panel("Prompt", canvas, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(170, 42), new Color(0.05f, 0.05f, 0.06f, 0.82f));
            promptText = UIKit.Label("Text", prompt, "", 21, Color.white, new Vector2(0, 0), new Vector2(170, 42), TextAnchor.MiddleCenter, true);

            // speech
            speech = UIKit.Panel("Speech", canvas, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(260, 44), new Color(1f, 0.98f, 0.93f, 0.95f));
            speechText = UIKit.Label("Text", speech, "", 20, new Color(0.15f, 0.12f, 0.1f), Vector2.zero, new Vector2(260, 44), TextAnchor.MiddleCenter, true);
            speechText.GetComponent<Shadow>().enabled = false;
            speechGroup = speech.gameObject.AddComponent<CanvasGroup>();
            speechGroup.alpha = 0f;

            // stunt banner
            var bn = new GameObject("Banner", typeof(RectTransform)).GetComponent<RectTransform>();
            bn.SetParent(canvas, false);
            UIKit.Place(bn, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1200, 150));
            bannerGroup = bn.gameObject.AddComponent<CanvasGroup>();
            banner = UIKit.Label("Big", bn, "", 58, UIKit.Gold, Vector2.zero, new Vector2(1200, 74), TextAnchor.MiddleCenter, true);
            bannerSub = UIKit.Label("Small", bn, "", 27, Color.white, new Vector2(0, -74), new Vector2(1200, 40), TextAnchor.MiddleCenter, true);
            bannerGroup.alpha = 0f;

            // control hint, fades after a while
            var hp = UIKit.Panel("Hint", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(1010, 46), new Color(0.05f, 0.05f, 0.06f, 0.6f));
            hint = UIKit.Label("Text", hp, "", 20, UIKit.Cream, Vector2.zero, new Vector2(1010, 46), TextAnchor.MiddleCenter);
            hintGroup = hp.gameObject.AddComponent<CanvasGroup>();
            BuildMap();
        }

        static RectTransform MakeImage(string n, Transform parent, Color c, Vector2 size)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchorMin = rt.anchorMax = parent is RectTransform && n != "Hole" ? Vector2.zero : new Vector2(0.5f, 0.5f);
            var i = go.GetComponent<Image>();
            i.color = c;
            i.raycastTarget = false;
            return rt;
        }

        // ------------------------------------------------------------------ map
        void BuildMap()
        {
            disc = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            arrow = new Texture2D(48, 48, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(63.5f - new Vector2(x - 63.5f, y - 63.5f).magnitude)));
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    float w = (44f - y) * 0.45f, dx = Mathf.Abs(x - 23.5f);
                    float notch = 14f - dx * 0.75f;
                    float a = Mathf.Clamp01(w - dx) * Mathf.Clamp01(y - Mathf.Max(3f, notch));
                    float edge = Mathf.Clamp01(Mathf.Min(w - dx, y - Mathf.Max(3f, notch)) - 3f);
                    arrow.SetPixel(x, y, new Color(edge, edge * 0.78f + 0.1f, edge * 0.15f, a));
                }
            disc.Apply();
            arrow.Apply();
            Sprite Make(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));

            var rim = MakeImage("MapRim", canvas, new Color(1f, 1f, 1f, 0.92f), new Vector2(196, 196));
            rim.anchoredPosition = new Vector2(134, 134);
            rim.GetComponent<Image>().sprite = Make(disc);
            var mask = MakeImage("MapMask", canvas, Color.white, new Vector2(186, 186));
            mask.anchoredPosition = new Vector2(134, 134);
            mask.GetComponent<Image>().sprite = Make(disc);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            mapTexture = new Texture2D(1024, 1024, TextureFormat.RGB24, true) { name = "SandboxMap" };
            var go = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            UIKit.Stretch(go.GetComponent<RectTransform>(), mask);
            map = go.GetComponent<RawImage>();
            map.texture = mapTexture;
            map.raycastTarget = false;

            RectTransform Dot(string n, Color c, float s, Texture2D t)
            {
                var d = MakeImage(n, mask, c, new Vector2(s, s));
                d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f);
                d.GetComponent<Image>().sprite = Make(t);
                return d;
            }
            goalDot = Dot("Goal", UIKit.Gold, 18, disc);
            cartDot = Dot("Cart", new Color(0.35f, 0.85f, 0.35f), 15, disc);
            apeArrow = Dot("Ape", Color.white, 34, arrow);

            // looks straight down at the block
            var cg = new GameObject("MapCamera");
            cg.transform.SetParent(transform, false);
            cg.transform.SetPositionAndRotation(new Vector3(0f, 85f, 30f), Quaternion.Euler(90f, 0f, 0f));
            mapCam = cg.AddComponent<Camera>();
            mapCam.orthographic = true;
            mapCam.orthographicSize = MapWorld / 2f;
            mapCam.aspect = 1f;
            mapCam.nearClipPlane = 1f;
            mapCam.farClipPlane = 140f;
            mapCam.clearFlags = CameraClearFlags.SolidColor;
            mapCam.backgroundColor = new Color(0.17f, 0.56f, 0.76f);
            mapCam.enabled = false;
        }

        /// <summary>Takes the one picture the map uses, without haze.</summary>
        public void PhotographMap()
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var rt = RenderTexture.GetTemporary(1024, 1024, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(mapCam, request)) RenderPipeline.SubmitRenderRequest(mapCam, request);
            else { mapCam.targetTexture = rt; mapCam.Render(); mapCam.targetTexture = null; }
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            mapTexture.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
            mapTexture.Apply(true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            RenderSettings.fog = fog;
            Destroy(mapCam.gameObject);
        }

        Vector2 MapUv(Vector3 p) => new Vector2(p.x / MapWorld + 0.5f, (p.z - 30f) / MapWorld + 0.5f);

        void UpdateMap()
        {
            var c = MapUv(game.Ape.transform.position);
            float w = MapView / MapWorld;
            map.uvRect = new Rect(c.x - w / 2f, c.y - w / 2f, w, w);
            apeArrow.localRotation = Quaternion.Euler(0f, 0f, -game.Ape.Facing);
            Pin(cartDot, game.Cart.transform.position, c, game.Ape.State != ApeState.Cart);
            Pin(goalDot, game.GoalPosition, c, game.MissionActive);
        }

        void Pin(RectTransform dot, Vector3 p, Vector2 centre, bool show)
        {
            dot.gameObject.SetActive(show);
            dot.anchoredPosition = Vector2.ClampMagnitude((MapUv(p) - centre) * (186f * MapWorld / MapView), 84f);
        }

        // ------------------------------------------------------------------ messages
        public void Objective(string title, string text) { objTitle.text = title; objText.text = text; }

        public void Hint(string text, float seconds) { hint.text = text; hintUntil = Time.time + seconds; }

        public void Banner(string big, string small)
        {
            banner.text = big;
            bannerSub.text = small;
            bannerAt = Time.time;
        }

        public void Speech(Townsperson who, string text)
        {
            speaker = who;
            speechText.text = text;
            float w = speechText.preferredWidth + 34f;
            speech.sizeDelta = new Vector2(Mathf.Min(w, 420f), 44f);
            speechText.rectTransform.sizeDelta = speech.sizeDelta;
            speechUntil = Time.time + 2.2f;
        }

        // ------------------------------------------------------------------ per frame
        bool ToCanvas(Vector3 world, out Vector2 p)
        {
            var s = game.Cam.Cam.WorldToViewportPoint(world);
            p = new Vector2(s.x * canvas.rect.width, s.y * canvas.rect.height);
            return s.z > 0.3f;
        }

        void LateUpdate()
        {
            if (game.Ape == null || game.Cam.Cam == null) return;
            UpdateMap();
            UpdatePrompt();

            bool talk = Time.time < speechUntil && speaker != null && ToCanvas(speaker.transform.position + Vector3.up * 2.0f, out var sp);
            if (talk) { ToCanvas(speaker.transform.position + Vector3.up * 2.0f, out sp); speech.anchoredPosition = sp; }
            speechGroup.alpha = Mathf.MoveTowards(speechGroup.alpha, talk ? 1f : 0f, Time.deltaTime * 7f);

            float age = Time.time - bannerAt;
            bannerGroup.alpha = Mathf.Clamp01(age / 0.12f) * Mathf.Clamp01((3.6f - age) / 0.6f);
            float pop = 1f + 0.35f * Mathf.Exp(-age * 9f) * Mathf.Cos(age * 22f);
            banner.transform.parent.localScale = Vector3.one * Mathf.Clamp(pop, 0.8f, 1.35f);
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, Time.time < hintUntil ? 1f : 0f, Time.deltaTime * 2f);
        }

        void UpdatePrompt()
        {
            var ape = game.Ape;
            string text = null;
            Vector3 at = default;
            bool isGrab = false;
            if (!game.InputBlocked)
            {
                if (ape.CartTargeted) { text = "[Space]  Drop in"; at = game.Cart.SeatPosition + Vector3.up * 1.4f; isGrab = true; }
                else if (ape.Target != null) { text = ape.State == ApeState.Swing ? "[Space]  Swing" : "[Space]  Grab"; at = ape.Target.Position; isGrab = true; }
                if (ape.State == ApeState.Ground && (!isGrab || ape.NearCart || ape.NearProp != null))
                {
                    if (ape.NearCart) { text = "[E]  Drive"; at = game.Cart.SeatPosition + Vector3.up * 1.0f; isGrab = false; }
                    else if (ape.NearProp != null) { text = ape.NearProp.IsBlower ? "[E]  Leaf blower" : "[E]  Pick up"; at = ape.NearProp.Centre + Vector3.up * 0.25f; isGrab = false; }
                }
                if (text == null && ape.Carried != null) { text = ape.Carried.IsBlower ? "[LMB]  Blow" : "[LMB]  Throw"; at = ape.Centre + Vector3.up * 1.15f; }
            }
            bool show = text != null && ToCanvas(at, out _);
            prompt.gameObject.SetActive(show);
            diamond.gameObject.SetActive(show);
            line.gameObject.SetActive(show);
            if (!show) return;
            ToCanvas(at, out var p);
            p.x = Mathf.Clamp(p.x, 40f, canvas.rect.width - 260f);
            p.y = Mathf.Clamp(p.y, 60f, canvas.rect.height - 90f);
            float size = 15f + 3f * Mathf.Sin(Time.time * 6f);
            diamond.anchoredPosition = p;
            diamond.sizeDelta = new Vector2(size, size);
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var q = p + new Vector2(26f, 32f);
            line.anchoredPosition = p;
            line.sizeDelta = new Vector2(2.5f, 40f);
            line.localRotation = Quaternion.Euler(0f, 0f, -39f);
            if (promptText.text != text)
            {
                promptText.text = text;
                float w = promptText.preferredWidth + 30f;
                prompt.sizeDelta = new Vector2(w, 42f);
                promptText.rectTransform.sizeDelta = prompt.sizeDelta;
            }
            prompt.anchoredPosition = q;
        }

        void OnDestroy()
        {
            Destroy(mapTexture);
            Destroy(disc);
            Destroy(arrow);
        }
    }
}
