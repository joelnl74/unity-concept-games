using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using ConceptGames.FourMages;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The same pictures of the boss room before and after a change: everybody stands in the same place, the same red areas
/// lie on the floor and time stands still. Start Play mode in NorthWalk, then run DepthLook.Court (boss room) or
/// DepthLook.Rooms (the other rooms, calm) or DepthLook.FirstFloor and SecondFloor. DepthLook.Speed measures how long a picture takes. The word in "depth_prefix.txt" beside the clone starts every file name.
/// </summary>
public static class DepthLook
{
    private const int Width = 1920;
    private const int Height = 1080;
    private const int Works = 2;
    private const float SettleSeconds = 1.3f;
    private const float StepSeconds = 0.12f;

    private static RenderTexture picture;
    private static RenderTexture screen;
    private static Texture2D reader;

    private static Battle Fight => UnityEngine.Object.FindAnyObjectByType<FourMagesGame>().Battle;

    private static string Folder => Application.dataPath + "/../../shots/";

    public static async Task<string> Court()
    {
        Prepare();
        await Calm("court_calm_north", Works, new Vector2(33.5f, 21f));
        await Calm("court_calm_middle", Works, new Vector2(33.5f, 12f));
        await Calm("court_calm_south", Works, new Vector2(33.5f, 6.5f));
        await Full("court_fight_middle", new Vector2(33.5f, 12f), new Vector2(33.5f, 15f), 24);
        await Full("court_fight_south", new Vector2(31f, 6.2f), new Vector2(33.5f, 10.5f), 24);
        await Full("court_fight_west", new Vector2(24.5f, 13f), new Vector2(29f, 14f), 20);
        await Full("court_fight_north", new Vector2(36f, 20f), new Vector2(33.5f, 17.5f), 24);
        return "ok";
    }

    public static async Task<string> Rooms()
    {
        Prepare();
        await Calm("room_walk", 0, new Vector2(-5f, 8.5f));
        await Calm("room_nave", 1, new Vector2(-8f, 6.5f));
        await Calm("room_lion", 1, new Vector2(3f, -12f));
        await Calm("room_sluice", Works, new Vector2(-7f, 1.5f));
        await Calm("room_channel", Works, new Vector2(-4f, -9f));
        await Calm("room_wheel", Works, new Vector2(-5f, 20f));
        return "ok";
    }

    /// <summary>All eight rooms of the first floor, calm, and a full fight in three of them.</summary>
    public static async Task<string> FirstFloor()
    {
        Prepare();
        await Calm("one_landing", 0, new Vector2(-33.5f, -17.5f));
        await Calm("one_fork", 0, new Vector2(-8f, -10f));
        await Calm("one_scriptorium", 0, new Vector2(-29.5f, 2.5f));
        await Calm("one_gallery", 0, new Vector2(1.5f, 19.5f));
        await Calm("one_weight", 0, new Vector2(7.5f, -8.5f));
        await Calm("one_store", 0, new Vector2(8f, -22f));
        await Calm("one_bell_hall", 0, new Vector2(24f, -4f));
        await Calm("one_skull", 0, new Vector2(31f, 14f));
        await Full("one_fight_fork", new Vector2(-8f, -14f), new Vector2(-8f, -9f), 22, 0);
        await Full("one_fight_gallery", new Vector2(1.5f, 12f), new Vector2(3f, 19f), 22, 0);
        await Full("one_fight_bell_hall", new Vector2(24f, -12f), new Vector2(24f, -6f), 22, 0);
        return "ok";
    }

    /// <summary>All six rooms of the second floor, calm, and a full fight in three of them.</summary>
    public static async Task<string> SecondFloor()
    {
        Prepare();
        await Calm("two_landing", 1, new Vector2(-31f, 12f));
        await Calm("two_nave", 1, new Vector2(-6f, 15.5f));
        await Calm("two_vigil", 1, new Vector2(23.5f, 16f));
        await Calm("two_relic", 1, new Vector2(-31.5f, -10f));
        await Calm("two_graves", 1, new Vector2(-3f, -14f));
        await Calm("two_stair", 1, new Vector2(28f, -12f));
        await Full("two_fight_nave", new Vector2(-6f, 5.5f), new Vector2(-6f, 13f), 22, 1);
        await Full("two_fight_graves", new Vector2(2f, -21f), new Vector2(3f, -14f), 22, 1);
        await Full("two_fight_stair", new Vector2(28f, -18f), new Vector2(28f, -12f), 22, 1);
        return "ok";
    }

    /// <summary>How long one picture of the full boss fight takes at three places. Other programs disturb it, so measure
    /// the old and the new room in turns, and compare only numbers of the same few minutes.</summary>
    public static async Task<string> Speed()
    {
        Prepare();
        QualitySettings.vSyncCount = 0;
        var places = new[] { new Vector2(33.5f, 12f), new Vector2(31f, 6.2f), new Vector2(36f, 20f) };
        string result = "ms per picture, whole frame:";
        foreach (Vector2 place in places)
        {
            await StandStill(place, new Vector2(33.5f, 14f), 24);
            DrawingTime(30);
            float drawing = DrawingTime(300);
            var frames = new float[200];
            for (int i = 0; i < frames.Length; i++)
            {
                await Awaitable.NextFrameAsync();
                frames[i] = Time.unscaledDeltaTime * 1000f;
            }
            Array.Sort(frames);
            result += $"  {drawing:0.00} {frames[frames.Length / 2]:0.00} |";
        }
        Time.timeScale = 1f;
        return result;
    }

    /// <summary>The channel of the Sluice hall without the HUD, as the ground for the water sample.</summary>
    public static async Task<string> Water()
    {
        Prepare();
        await Stand(Works, new Vector2(-1.5f, -4f));
        RenderTexture.active = screen;
        foreach (UnityEngine.UIElements.UIDocument hud in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
        {
            hud.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
        }
        await Awaitable.WaitForSecondsAsync(0.3f);
        Save("water");
        return "ok";
    }

    private static void Prepare()
    {
        picture = new RenderTexture(Width, Height, 24);
        screen = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        reader = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        Camera.main.targetTexture = picture;
        var document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
        PanelSettings own = UnityEngine.Object.Instantiate(document.panelSettings);
        own.clearColor = true;
        own.colorClearValue = Color.clear;
        own.targetTexture = screen;
        document.panelSettings = own;
        Directory.CreateDirectory(Folder);
    }

    private static async Task Calm(string name, int floor, Vector2 place)
    {
        await Stand(floor, place);
        Fight.Crowd.Clear();
        for (int i = 0; i < Fight.Threats.Length; i++)
        {
            Fight.Threats[i] = default;
        }
        await Awaitable.WaitForSecondsAsync(0.25f);
        Save(name);
    }

    /// <summary>Boss, a ring of enemies and four kinds of red areas, drawn while the fight stands still.</summary>
    private static async Task Full(string name, Vector2 place, Vector2 boss, int enemies, int floor = Works)
    {
        Threat[] threats = await StandStill(place, boss, enemies, floor);
        Save(name);
        for (int i = 0; i < 4; i++)
        {
            threats[i] = default;
        }
        Time.timeScale = 1f;
    }

    private static async Task<Threat[]> StandStill(Vector2 place, Vector2 boss, int enemies, int floor = Works)
    {
        await Stand(floor, place);
        Battle fight = Fight;
        fight.Crowd.TrySpawn(boss, floor == Works ? EnemyKind.Boss : EnemyKind.Brute);
        EnemyKind[] kinds = { EnemyKind.Skeleton, EnemyKind.Skeleton, EnemyKind.Archer, EnemyKind.Skeleton, EnemyKind.Runner, EnemyKind.Skeleton, EnemyKind.Brute, EnemyKind.Skeleton };
        for (int i = 0; i < enemies; i++)
        {
            float angle = i * 2.4f;
            float far = 3.4f + i % 5 * 1.1f;
            fight.Crowd.TrySpawn(boss + new Vector2(Mathf.Cos(angle) * far * 1.5f, Mathf.Sin(angle) * far), kinds[i % kinds.Length]);
        }
        await Awaitable.WaitForSecondsAsync(StepSeconds);
        Time.timeScale = 0f;
        Threat[] threats = fight.Threats;
        for (int i = 0; i < threats.Length; i++)
        {
            threats[i] = default;
        }
        threats[0] = Red(ThreatShape.Circle, place + new Vector2(2.2f, -0.4f), Vector2.right, 2f, 0f);
        threats[1] = Red(ThreatShape.Circle, place + new Vector2(-3.4f, 1.1f), Vector2.right, 2f, 0f);
        threats[2] = Red(ThreatShape.Cone, boss, (place - boss).normalized, 6f, 28f);
        threats[3] = Red(ThreatShape.Lane, boss + new Vector2(8f, 2f), (place - boss - new Vector2(8f, 2f)).normalized, 9f, 0.5f);
        for (int i = 0; i < 20; i++)
        {
            await Awaitable.NextFrameAsync();
        }
        // Things that turn faint do so over scaled time
        Time.timeScale = 0.05f;
        float faded = Time.time + 0.2f;
        while (Time.time < faded)
        {
            await Awaitable.NextFrameAsync();
        }
        return threats;
    }

    /// <summary>Milliseconds to draw one picture, 1920x1080, until the graphics card is done with it. The median of many.</summary>
    private static float DrawingTime(int pictures)
    {
        var watch = new System.Diagnostics.Stopwatch();
        var times = new float[pictures];
        for (int i = 0; i < pictures; i++)
        {
            watch.Restart();
            Camera.main.Render();
            RenderTexture.active = picture;
            reader.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // waits for the graphics card
            times[i] = (float)watch.Elapsed.TotalMilliseconds;
        }
        RenderTexture.active = null;
        Array.Sort(times);
        return times[pictures / 2];
    }

    private static Threat Red(ThreatShape shape, Vector2 place, Vector2 direction, float reach, float width)
    {
        return new Threat
        {
            IsActive = true, Shape = shape, Kind = EnemyKind.Boss, Place = place, Direction = direction,
            Reach = reach, Width = width, TotalSeconds = 20f, RemainingSeconds = 9f
        };
    }

    private static async Task Stand(int floor, Vector2 place)
    {
        Battle fight = Fight;
        Time.timeScale = 1f;
        if (fight.RoomNumber != floor)
        {
            typeof(Battle).GetMethod("Travel", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fight, new object[] { floor });
            float latest = Time.time + 6f;
            while ((fight.RoomNumber != floor || fight.Phase != BattlePhase.Exploring) && Time.time < latest)
            {
                await Awaitable.NextFrameAsync();
            }
        }
        fight.Crowd.Clear();
        foreach (Mage mage in fight.Mages)
        {
            mage.Place(place + new Vector2((mage.Slot - 1.5f) * 1.7f, mage.Slot % 2 * 0.7f));
        }
        await Awaitable.WaitForSecondsAsync(SettleSeconds);
        fight.Crowd.Clear();
        foreach (Mage mage in fight.Mages)
        {
            mage.Place(place + new Vector2((mage.Slot - 1.5f) * 1.7f, mage.Slot % 2 * 0.7f));
        }
        await Awaitable.WaitForSecondsAsync(0.1f);
    }

    private static void Save(string name)
    {
        Camera.main.Render();
        Color32[] whole = Read(picture);
        Color32[] hud = Read(screen);
        for (int i = 0; i < whole.Length; i++)
        {
            float left = 1f - hud[i].a / 255f;
            whole[i] = new Color32(
                (byte)Mathf.Min(255f, whole[i].r * left + hud[i].r), (byte)Mathf.Min(255f, whole[i].g * left + hud[i].g),
                (byte)Mathf.Min(255f, whole[i].b * left + hud[i].b), 255);
        }
        reader.SetPixels32(whole);
        string prefixFile = Application.dataPath + "/../../depth_prefix.txt";
        string prefix = File.Exists(prefixFile) ? File.ReadAllText(prefixFile).Trim() : "";
        File.WriteAllBytes(Folder + prefix + name + ".png", reader.EncodeToPNG());
    }

    private static Color32[] Read(RenderTexture from)
    {
        RenderTexture old = RenderTexture.active;
        RenderTexture.active = from;
        reader.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = old;
        return reader.GetPixels32();
    }
}
