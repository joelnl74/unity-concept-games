using ConceptGames;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OrangutanSandbox
{
    /// <summary>
    /// The compact HUD: an optional objective top left, a small round map bottom left, and one contextual prompt pinned to
    /// the hold or thing Space or E would use. Position, colour and font of everything are in the Hud prefab.
    /// </summary>
    [DefaultExecutionOrder(100)]     // after the camera, so markers do not trail behind the picture
    public class SandboxHud : MonoBehaviour
    {
        const int MapPixels = 1024;

        [SerializeField] RectTransform canvas;

        [Header("Objective")]
        [SerializeField] Text objTitle;
        [SerializeField] Text objText;

        [Header("Prompt at a hold or prop")]
        [SerializeField] RectTransform prompt;
        [SerializeField] Text promptText;
        [SerializeField] RectTransform diamond;
        [SerializeField] RectTransform line;

        [Header("What people say")]
        [SerializeField] RectTransform speech;
        [SerializeField] Text speechText;
        [SerializeField] CanvasGroup speechGroup;
        [Tooltip("Seconds a remark stays.")]
        [SerializeField, Min(0f)] float speechTime = 2.2f;

        [Header("Banner after a stunt")]
        [SerializeField] CanvasGroup bannerGroup;
        [SerializeField] Text banner;
        [SerializeField] Text bannerSub;
        [Tooltip("Dark plate behind the banner. Its width follows the text.")]
        [SerializeField] RectTransform bannerBack;
        [Tooltip("Seconds the banner stays.")]
        [SerializeField, Min(0.7f)] float bannerTime = 3.6f;

        [Header("Hint along the bottom")]
        [SerializeField] CanvasGroup hintGroup;
        [SerializeField] Text hint;

        [Header("Map")]
        [SerializeField] RawImage map;
        [SerializeField] RectTransform apeArrow;
        [SerializeField] RectTransform cartDot;
        [SerializeField] RectTransform goalDot;
        [Tooltip("Looks straight down and takes one picture of the block when the game starts. Its size decides how much of the world the map covers.")]
        [SerializeField] Camera mapCamera;
        [Tooltip("Metres of the world visible in the round window.")]
        [SerializeField, Min(5f)] float mapView = 62f;

        SandboxGame game;
        Texture2D mapTexture;
        Vector2 mapCentre;
        float mapWorld, mapWindow;
        Townsperson speaker;

        // what is on screen right now, for the tests; null when it is not showing
        public string PromptShown => prompt.gameObject.activeSelf ? promptText.text : null;
        public string HintShown => Time.time < hintUntil ? hint.text : null;
        public string BannerShown => Time.time - bannerAt < bannerTime ? bannerSub.text : null;

        float speechUntil, bannerAt = -10f, hintUntil;

        public void Init(SandboxGame g)
        {
            game = g;
            speechGroup.alpha = bannerGroup.alpha = 0f;
            mapWorld = mapCamera.orthographicSize * 2f;
            mapCentre = new Vector2(mapCamera.transform.position.x, mapCamera.transform.position.z);
            mapWindow = ((RectTransform)map.transform.parent).rect.width;
            mapCamera.enabled = false;
            mapTexture = new Texture2D(MapPixels, MapPixels, TextureFormat.RGB24, true) { name = "SandboxMap" };
            map.texture = mapTexture;
        }

        // ------------------------------------------------------------------ map
        /// <summary>Takes the one picture the map uses, without haze.</summary>
        public void PhotographMap()
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            game.Level.Water.Plain(true);
            game.Life.ShowTravellers(false);
            var rt = RenderTexture.GetTemporary(MapPixels, MapPixels, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(mapCamera, request)) RenderPipeline.SubmitRenderRequest(mapCamera, request);
            else { mapCamera.targetTexture = rt; mapCamera.Render(); mapCamera.targetTexture = null; }
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            mapTexture.ReadPixels(new Rect(0, 0, MapPixels, MapPixels), 0, 0);
            mapTexture.Apply(true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            RenderSettings.fog = fog;
            game.Level.Water.Plain(false);
            game.Life.ShowTravellers(true);
        }

        Vector2 MapUv(Vector3 p) => new Vector2((p.x - mapCentre.x) / mapWorld + 0.5f, (p.z - mapCentre.y) / mapWorld + 0.5f);

        void UpdateMap()
        {
            var c = MapUv(game.Ape.transform.position);
            float w = mapView / mapWorld;
            map.uvRect = new Rect(c.x - w / 2f, c.y - w / 2f, w, w);
            apeArrow.localRotation = Quaternion.Euler(0f, 0f, -game.Ape.Facing);
            Pin(cartDot, game.Cart.transform.position, c, game.Ape.State != ApeState.Cart);
            Pin(goalDot, game.GoalPosition, c, game.MissionActive);
        }

        void Pin(RectTransform dot, Vector3 p, Vector2 centre, bool show)
        {
            dot.gameObject.SetActive(show);
            dot.anchoredPosition = Vector2.ClampMagnitude((MapUv(p) - centre) * (mapWindow * mapWorld / mapView), mapWindow * 0.45f);
        }

        // ------------------------------------------------------------------ messages
        public void Objective(string title, string text) { objTitle.text = title; objText.text = text; }

        public void Hint(string text, float seconds) { hint.text = text; hintUntil = Time.time + seconds; }

        /// <summary>Takes a hint away early, but only if it is still this one.</summary>
        public void HideHint(string text) { if (hint.text == text) hintUntil = Time.time; }

        public void Banner(string big, string small)
        {
            banner.text = big;
            bannerSub.text = small;
            bannerBack.sizeDelta = new Vector2(Mathf.Min(Mathf.Max(banner.preferredWidth, bannerSub.preferredWidth) + 80f, 1240f), string.IsNullOrEmpty(small) ? 94f : 136f);
            bannerAt = Time.time;
        }

        public void Speech(Townsperson who, string text)
        {
            speaker = who;
            speechText.text = text;
            float w = speechText.preferredWidth + 34f;
            speech.sizeDelta = new Vector2(Mathf.Min(w, 420f), 44f);
            speechText.rectTransform.sizeDelta = speech.sizeDelta;
            speechUntil = Time.time + speechTime;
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
            bannerGroup.alpha = Mathf.Clamp01(age / 0.12f) * Mathf.Clamp01((bannerTime - age) / 0.6f);
            float pop = 1f + 0.35f * Mathf.Exp(-age * 9f) * Mathf.Cos(age * 22f);
            bannerGroup.transform.localScale = Vector3.one * Mathf.Clamp(pop, 0.8f, 1.35f);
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
                bool mark = ape.MarksTarget;
                if (mark && ape.CartTargeted) { text = "[Space]  Drop in"; at = game.Cart.SeatPosition + Vector3.up * 1.4f; isGrab = true; }
                else if (mark && ape.Target != null) { text = ape.State == ApeState.Swing ? "[Space]  Swing" : ape.State == ApeState.Cart ? "[Space]  Leap" : "[Space]  Grab"; at = ape.Target.Position; isGrab = true; }
                // the E key asks the same question, so the prompt cannot name anything else
                var use = ape.Interaction;
                if (ape.OnFeet && use == Interaction.EnterCart) { text = "[E]  Drive"; at = game.Cart.SeatPosition + Vector3.up * 1.0f; isGrab = false; }
                else if (use == Interaction.Snatch) { text = "[E]  Take the " + ape.NearPerson.Things.Loot.Definition.Label; at = ape.NearPerson.transform.position + Vector3.up * 1.9f; isGrab = false; }
                else if (use == Interaction.GiveBack) { text = "[E]  Give it back"; at = ape.NearPerson.transform.position + Vector3.up * 1.9f; isGrab = false; }
                else if (use == Interaction.PickUp && (ape.OnFeet || text == null && ape.State == ApeState.Cart && Mathf.Abs(game.Cart.Speed) < 1f)) { text = ape.NearProp.IsBlower ? "[E]  Leaf blower" : "[E]  Pick up"; at = ape.NearProp.Centre + Vector3.up * 0.25f; isGrab = false; }
                if (text == null && ape.Carried != null) { text = ape.Carried.IsBlower ? "[LMB]  Blow" : "[LMB]  Throw"; at = ape.Centre + Vector3.up * 1.15f; }
            }
            bool ahead = ToCanvas(at, out var p);
            bool show = text != null && (ahead || isGrab);
            prompt.gameObject.SetActive(show);
            diamond.gameObject.SetActive(show);
            line.gameObject.SetActive(show);
            if (!show) return;
            if (!ahead)     // behind the camera: point to the side it is on
            {
                bool right = game.Cam.Cam.transform.InverseTransformPoint(at).x > 0f;
                p = new Vector2(right ? canvas.rect.width : 0f, canvas.rect.height * 0.5f);
            }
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

        void OnDestroy() => Destroy(mapTexture);
    }
}
