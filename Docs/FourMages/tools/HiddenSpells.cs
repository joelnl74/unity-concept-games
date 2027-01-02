// Shows every hidden spell with the keys on screen, and writes a film: one picture per frame and the sound, to ../shots/hidden/<part>.
// Open Assets/Games/FourMages/FourMages.unity (the yard) or NorthWalk.unity (the dungeon), play, and run one part at a time: HiddenSpells.Part1 to Part7, or Look for single pictures.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks; using ConceptGames.FourMages; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.UIElements; using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
public static class HiddenSpells
{
    sealed class Show { public string Title, Text, Casts; public char Crowd; public float After; public Show(string title, string casts, char crowd, float after, string text) { Title = title; Casts = casts; Crowd = crowd; After = after; Text = text; } }
    // A cast: the keys, then > forward or < around. Crowd: c a group, l a row, r around the mage, f far away. ! is the dodge
    static readonly Show[] Shows = {
        new("Blink", "!", 'f', .5f, "the dodge of a mage"),
        new("Pressure cooker", "QEQ>", 'c', 2.6f, "Fire, Water, Fire: three blasts, each one wider"), new("Fire whirl", "QRQ>", 'c', 4.6f, "Fire, Storm, Fire: walks on and pulls everybody in"), new("Volcano", "QFQ>", 'c', 3.6f, "Fire, Earth, Fire: lava bombs rain around it"),
        new("White fog", "EQE>", 'c', 2.6f, "Water, Fire, Water: a huge mist to hide in, and the start of a storm"), new("Echoing lightning", "ERE>", 'c', 2.8f, "Water, Storm, Water: strikes three times, wider each time"), new("Mudslide", "EFE>", 'c', 3.4f, "Water, Earth, Water: carries them away"),
        new("Ball lightning", "RQR>", 'c', 5.6f, "Storm, Fire, Storm: drifts, strikes and bursts"), new("Storm mantle", "RER>", 'r', 5f, "Storm, Water, Storm: lightning stays around you"), new("Railstone", "RFR>", 'l', 2f, "Storm, Earth, Storm: straight through everybody"),
        new("Buried ember", "FQF>", 'f', 4.5f, "Earth, Fire, Earth: waits until somebody steps on it"), new("Sinkhole", "FEF>", 'c', 3.8f, "Earth, Water, Earth: swallows the middle"), new("Faultline", "FRF>", 'l', 2f, "Earth, Storm, Earth: rock runs along a line"),
        new("Living storm", "EQE> RR>", 'c', 6f, "Storm twice into any steam"), new("Firedamp", "EQ> QQ>", 'c', 2.2f, "Fire twice into any steam"), new("Glass burst", "QF> EE>", 'c', 2.6f, "Water twice onto magma"),
        new("Baked clay", "EF> QQ>", 'c', 3f, "Fire twice onto mud: nobody walks away"), new("Shattered floor", "EF> QQ> FF>", 'c', 2.4f, "then Earth twice onto the baked clay"), new("Hail of stones", "REQ> FF>", 'c', 4f, "Earth twice under a thundercloud"),
        new("Railstone, around", "RFR<", 'r', 1.8f, "the other button casts around you"), new("Faultline, around", "FRF<", 'r', 2f, "four lines at once"), new("Mudslide, around", "EFE<", 'r', 3f, "four slides at once"), new("Fire whirl, around", "QRQ<", 'r', 4f, "three whirls at once") };
    static readonly Dictionary<char, (Key key, string pad, string element)> Keys = new() { { 'Q', (Key.Q, "A", "Fire") }, { 'E', (Key.E, "B", "Water") }, { 'R', (Key.R, "X", "Storm") }, { 'F', (Key.F, "Y", "Earth") } };
    static readonly Color[] Colours = { new(1, .48f, .2f), new(.35f, .68f, 1), new(.72f, .52f, 1), new(.72f, .6f, .45f) };
    static Vector2 Home = new(-3.5f, -2), Friends = new(-22, -12.5f);
    static FourMagesGame game; static Battle b; static RenderTexture cam, ui, mix; static Texture2D tex, tex2; static string dir; static int n; static bool films; static Keyboard k; static Mouse m; static Vector2 aim; static readonly List<Key> down = new(); static MouseButton? click; static VisualElement bar; static Label title, text; static VisualElement row, padRow; static readonly List<VisualElement> caps = new();
    static void Setup(string part)
    {
        game = UnityEngine.Object.FindAnyObjectByType<FourMagesGame>(); b = game.Battle; cam = new RenderTexture(1920, 1080, 24); ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); mix = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32); Camera.main.targetTexture = cam;
        var d = UnityEngine.Object.FindAnyObjectByType<UIDocument>(); var ps = UnityEngine.Object.Instantiate(d.panelSettings); ps.clearColor = true; ps.colorClearValue = Color.clear; ps.targetTexture = ui; d.panelSettings = ps; tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex2 = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
        dir = Application.dataPath + "/../../shots/hidden/" + part; if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); n = 0;
        var s = InputSystem.settings; s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); m = Mouse.current ?? InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(k); InputSystem.EnableDevice(m); b.Crowd.BeatAll();
    }
    static VisualElement Box(VisualElement parent, FlexDirection way) { var v = new VisualElement(); v.style.flexDirection = way; v.style.alignItems = Align.Center; parent.Add(v); return v; }
    static Label Line(VisualElement parent, string t, int size, Color c) { var l = new Label(t); l.style.fontSize = size; l.style.color = c; l.style.unityTextAlign = TextAnchor.MiddleCenter; parent.Add(l); return l; }
    static void MakeBar()
    {
        var root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement; foreach (string hide in new[] { "top", "controls", "recipes" }) { var e = root.Q(hide); if (e != null) e.style.display = DisplayStyle.None; }
        root.Q("film")?.RemoveFromHierarchy(); bar = new VisualElement { name = "film" }; root.Add(bar); bar.style.position = Position.Absolute; bar.style.top = 22; bar.style.right = 26; bar.style.alignItems = Align.FlexEnd; title = Line(bar, "", 60, Color.white); text = Line(bar, "", 30, new Color(.82f, .84f, .95f)); row = Box(bar, FlexDirection.Row); padRow = Box(bar, FlexDirection.Row);
    }
    static VisualElement Cap(VisualElement parent, string t, Color c)
    {
        var l = Line(parent, t, 34, Color.white); l.style.backgroundColor = new Color(.08f, .07f, .14f, .9f); l.style.borderTopColor = l.style.borderBottomColor = l.style.borderLeftColor = l.style.borderRightColor = c; l.style.borderTopWidth = l.style.borderBottomWidth = l.style.borderLeftWidth = l.style.borderRightWidth = 3; l.style.paddingLeft = l.style.paddingRight = 12; l.style.paddingTop = l.style.paddingBottom = 3; l.style.marginLeft = l.style.marginRight = 4; l.style.marginTop = 5; l.style.minWidth = 46; l.userData = c; return l;
    }
    static void Fill(Show s)
    {
        title.text = s.Title; text.text = s.Text; row.Clear(); padRow.Clear(); caps.Clear();
        foreach (bool pad in new[] { false, true })
        {
            var r = pad ? padRow : row; Line(r, pad ? "controller " : "keyboard ", 26, new Color(.7f, .72f, .85f));
            foreach (char c in s.Casts) { if (c == ' ') { Line(r, "  then  ", 26, new Color(.7f, .72f, .85f)); continue; } caps.Add(c == '!' ? Cap(r, pad ? "LT" : "Space", Color.white) : c == '>' ? Cap(r, pad ? "RT" : "left click", Color.white) : c == '<' ? Cap(r, pad ? "RB" : "right click", Color.white) : Cap(r, pad ? Keys[c].pad : c.ToString(), Colours["QERF".IndexOf(c)])); }
        }
    }
    static void Light(int i, bool on) { int half = caps.Count / 2; foreach (int j in new[] { i, i + half }) caps[j].style.backgroundColor = on ? (Color)caps[j].userData * new Color(.75f, .75f, .75f, 1) : new Color(.08f, .07f, .14f, .9f); }
    static async Task Frame()
    {
        await Awaitable.NextFrameAsync(); var ks = new KeyboardState(); foreach (Key key in down) ks.Press(key); InputSystem.QueueStateEvent(k, ks); var ms = new MouseState { position = (Vector2)Camera.main.WorldToScreenPoint(aim) }; if (click.HasValue) ms = ms.WithButton(click.Value); InputSystem.QueueStateEvent(m, ms);
        for (int i = 1; i < 4; i++) { b.Mages[i].Place(Friends + Vector2.right * i); b.Mages[i].Heal(1); } b.Mages[0].Heal(1); if (films) Capture();
    }
    // Aims at the middle of the group, as a player does
    static void Aim(char crowd) { if (crowd != 'c') return; Vector2 sum = Vector2.zero; int count = 0; foreach (var e in b.Crowd.Enemies) if (e.IsAlive && e.Kind != EnemyKind.Dummy) { sum += e.Position; count++; } if (count > 0) aim = sum / count; }
    static async Task Frames(float seconds) { for (int i = 0; i < seconds * 30; i++) await Frame(); }
    static void Capture()
    {
        int c = AudioRenderer.GetSampleCountForCaptureFrame() * (AudioSettings.speakerMode == AudioSpeakerMode.Stereo ? 2 : 1); using (var a = new Unity.Collections.NativeArray<float>(c, Unity.Collections.Allocator.Temp)) { AudioRenderer.Render(a); using var f = new FileStream(dir + "/sound.raw", FileMode.Append); f.Write(a.Reinterpret<byte>(4).ToArray(), 0, c * 4); }
        Snap($"{dir}/{n++:0000}.jpg");
    }
    static void Snap(string file)
    {
        var o = RenderTexture.active; Graphics.Blit(cam, mix); RenderTexture.active = mix; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); Graphics.Blit(ui, mix); RenderTexture.active = mix; tex2.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = o; var p = tex.GetRawTextureData<byte>(); var q = tex2.GetRawTextureData<Color32>();
        for (int i = 0; i < q.Length; i++) { Color32 u = q[i]; if (u.a == 0) continue; int v = 255 - u.a; p[i * 3] = (byte)Math.Min(255, p[i * 3] * v / 255 + u.r); p[i * 3 + 1] = (byte)Math.Min(255, p[i * 3 + 1] * v / 255 + u.g); p[i * 3 + 2] = (byte)Math.Min(255, p[i * 3 + 2] * v / 255 + u.b); }
        File.WriteAllBytes(file, tex.EncodeToJPG(95));
    }
    static void Gather(char crowd)
    {
        var at = Home + new Vector2(8, 0); for (int i = 0; i < 18; i++) { float a = i * 2.4f, r = .6f * Mathf.Sqrt(i); var p = crowd switch { 'l' => Home + new Vector2(3.5f + i * .55f, (i % 3 - 1) * .55f), 'r' => Home + 4.2f * new Vector2(Mathf.Cos(i * .35f), Mathf.Sin(i * .35f)), 'f' => Home + new Vector2(11 + i * .35f, (i % 5 - 2) * .5f), _ => at + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)) }; b.Crowd.TrySpawn(p, i % 9 == 4 ? EnemyKind.Brute : EnemyKind.Skeleton); }
    }
    static async Task Play(Show s)
    {
        b.Crowd.BeatAll(); b.Mages[0].Place(Home); aim = Home + new Vector2(6, 0); Fill(s); films = false; Time.timeScale = 4; await Frames(s.Casts == "!" ? .4f : 2.2f); while (b.Zones.Any(z => z.IsActive) && Time.timeScale > 0) await Frame(); Time.timeScale = 1; films = filming; await Frames(.7f); if (s.Crowd == 'f' && s.Casts != "!") Gather(s.Crowd); await Frames(.35f); int cap = 0, at = 0, last = s.Casts.LastIndexOfAny(new[] { 'Q', 'E', 'R', 'F' });
        foreach (char c in s.Casts)
        {
            // They come up just before the cast, or they would stand around the mage by then
            if (at++ == last && s.Crowd != 'f') Gather(s.Crowd);
            if (c == ' ') { await Frames(.9f); continue; } Light(cap, true);
            if (c == '!') { for (int i = 0; i < 4; i++) { down.Add(new[] { Key.D, Key.W, Key.A, Key.S }[i]); await Frames(.15f); down.Add(Key.Space); await Frames(.1f); down.Remove(Key.Space); await Frames(1.1f); down.Clear(); } }
            else if (Keys.TryGetValue(c, out var key)) { down.Add(key.key); await Frames(.1f); down.Clear(); await Frames(.2f); }
            else { while (!b.Mages[0].CanCast) await Frame(); Aim(s.Crowd); click = c == '>' ? MouseButton.Left : MouseButton.Right; await Frames(.1f); click = null; }
            Light(cap++, false);
        }
        if (s.Title == "Storm mantle") down.Add(Key.D); await Frames(s.After); down.Clear(); Seen += " " + s.Title + " left " + b.Crowd.SkeletonCount + ";";
    }
    // On a floor of the dungeon (open NorthWalk.unity instead): the widest room, after its own fight is over
    static async Task Clear()
    {
        if (b.Arena.Grid == null) return; Home = new(17, -9); Friends = b.Mages[1].Position; films = false; Time.timeScale = 4;
        for (int i = 0; i < 150 || b.Floor.Remaining > 0 || b.Floor.Boons.IsOpen; i++) { b.Mages[0].Place(Home); b.Crowd.BeatAll(); b.Floor.StopFight(); if (b.Floor.Boons[0].IsOpen) b.Floor.Boons[0].TryTake(0, out _); await Frame(); }
        Time.timeScale = 1;
    }
    static string Seen; static bool filming;
    static async Task<string> Film(int first, int count)
    {
        Setup("p" + first.ToString("00")); MakeBar(); Seen = ""; filming = true; int errors = 0; string message = ""; Application.LogCallback log = (t, s, kind) => { if (kind == LogType.Exception || kind == LogType.Error) { if (errors++ == 0) message = t + s.Split('\n')[0]; } }; Application.logMessageReceived += log; Time.captureFramerate = 30; AudioRenderer.Start(); UnityEditor.EditorUtility.audioMasterMute = false;
        try { await Clear(); foreach (Show s in Shows.Skip(first).Take(count)) await Play(s); }
        finally { films = false; Time.captureFramerate = 0; Time.timeScale = 1; AudioRenderer.Stop(); UnityEditor.EditorUtility.audioMasterMute = true; Application.logMessageReceived -= log; }
        return $"{n} frames, rate {AudioSettings.outputSampleRate}, errors {errors} {message}{Seen}";
    }
    public static Task<string> Part1() => Film(0, 4); public static Task<string> Part2() => Film(4, 3); public static Task<string> Part3() => Film(7, 3); public static Task<string> Part4() => Film(10, 3); public static Task<string> Part5() => Film(13, 3); public static Task<string> Part6() => Film(16, 3); public static Task<string> Part7() => Film(19, 4);
}
